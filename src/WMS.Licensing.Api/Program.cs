using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using WMS.Licensing.Api.Data;
using WMS.Licensing.Api.Entities;
using WMS.Licensing.Api.Services;
using WMS.Licensing.Contracts.Dtos;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("LicensingDb");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<LicensingDbContext>(opt => opt.UseNpgsql(connectionString));
}
else
{
    builder.Services.AddDbContext<LicensingDbContext>(opt => opt.UseInMemoryDatabase("WmsLicensingDev"));
}

builder.Services.AddSingleton<TokenSignerService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "local",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();
app.UseRateLimiter();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LicensingDbContext>();
    db.Database.EnsureCreated();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "WMS.Licensing.Api" }));

app.MapGet("/api/v1/licenses/public-key", (TokenSignerService signer) =>
    Results.Text(signer.PublicKeyPem, "text/plain"));

app.MapPost("/api/v1/licenses/activate", async (
    ActivateLicenseRequest request,
    LicensingDbContext db,
    TokenSignerService signer,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.LicenseKey) || string.IsNullOrWhiteSpace(request.InstallationId))
    {
        return Results.BadRequest(new LicenseTokenResponse(false, null, "INVALID_REQUEST", "Chave de licença e InstallationId são obrigatórios."));
    }

    var keyHash = TokenSignerService.HashLicenseKey(request.LicenseKey);
    var license = await db.LicenseKeys
        .Include(l => l.Activations)
        .FirstOrDefaultAsync(l => l.KeyHash == keyHash, ct);

    if (license is null)
    {
        return Results.NotFound(new LicenseTokenResponse(false, null, "LICENSE_NOT_FOUND", "Chave de licença inválida."));
    }

    if (license.IsRevoked)
    {
        return Results.Json(
            new LicenseTokenResponse(false, null, "LICENSE_REVOKED", "Esta chave de licença foi revogada."),
            statusCode: StatusCodes.Status403Forbidden);
    }

    var now = DateTimeOffset.UtcNow;
    if (now >= license.ExpiresAtUtc)
    {
        return Results.Json(
            new LicenseTokenResponse(false, null, "LICENSE_EXPIRED", "Esta chave de licença expirou."),
            statusCode: StatusCodes.Status403Forbidden);
    }

    var activation = license.Activations.FirstOrDefault(a => a.InstallationId == request.InstallationId);
    if (activation is null)
    {
        if (license.Activations.Count >= license.MaxInstallations)
        {
            return Results.Json(
                new LicenseTokenResponse(false, null, "MAX_INSTALLATIONS_REACHED", "Limite máximo de instalações atingido para esta chave."),
                statusCode: StatusCodes.Status403Forbidden);
        }

        activation = new InstallationActivationEntity
        {
            LicenseKeyId = license.Id,
            InstallationId = request.InstallationId,
            AppVersion = request.AppVersion,
            OsPlatform = request.OsPlatform,
            ActivatedAtUtc = now,
            LastValidatedAtUtc = now
        };
        db.Activations.Add(activation);
    }
    else
    {
        activation.AppVersion = request.AppVersion;
        activation.OsPlatform = request.OsPlatform;
        activation.LastValidatedAtUtc = now;
    }

    await db.SaveChangesAsync(ct);

    var payload = new SignedLicensePayload(
        LicenseId: license.Id.ToString("D"),
        LicenseKeyMask: license.KeyMask,
        InstallationId: request.InstallationId,
        IssuedAtUtc: now,
        ExpiresAtUtc: license.ExpiresAtUtc,
        NextValidationDueUtc: now.AddHours(24),
        OfflineGraceUntilUtc: now.AddHours(72),
        IsRevoked: false);

    return Results.Ok(new LicenseTokenResponse(true, signer.Sign(payload), null, "Licença ativada com sucesso."));
});

app.MapPost("/api/v1/licenses/validate", async (
    ValidateLicenseRequest request,
    LicensingDbContext db,
    TokenSignerService signer,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.InstallationId))
    {
        return Results.BadRequest(new LicenseTokenResponse(false, null, "INVALID_REQUEST", "InstallationId é obrigatório."));
    }

    var activation = await db.Activations
        .Include(a => a.LicenseKey)
        .FirstOrDefaultAsync(a => a.InstallationId == request.InstallationId, ct);

    if (activation?.LicenseKey is null)
    {
        return Results.NotFound(new LicenseTokenResponse(false, null, "ACTIVATION_NOT_FOUND", "Instalação não encontrada."));
    }

    var license = activation.LicenseKey;
    if (license.IsRevoked)
    {
        return Results.Json(
            new LicenseTokenResponse(false, null, "LICENSE_REVOKED", "Esta licença foi revogada."),
            statusCode: StatusCodes.Status403Forbidden);
    }

    var now = DateTimeOffset.UtcNow;
    if (now >= license.ExpiresAtUtc)
    {
        return Results.Json(
            new LicenseTokenResponse(false, null, "LICENSE_EXPIRED", "Esta licença expirou."),
            statusCode: StatusCodes.Status403Forbidden);
    }

    activation.LastValidatedAtUtc = now;
    activation.AppVersion = request.AppVersion;
    await db.SaveChangesAsync(ct);

    var payload = new SignedLicensePayload(
        LicenseId: license.Id.ToString("D"),
        LicenseKeyMask: license.KeyMask,
        InstallationId: request.InstallationId,
        IssuedAtUtc: now,
        ExpiresAtUtc: license.ExpiresAtUtc,
        NextValidationDueUtc: now.AddHours(24),
        OfflineGraceUntilUtc: now.AddHours(72),
        IsRevoked: false);

    return Results.Ok(new LicenseTokenResponse(true, signer.Sign(payload), null, "Licença validada com sucesso."));
});

app.MapPost("/api/v1/admin/licenses", async (
    HttpContext http,
    CreateLicenseRequest request,
    LicensingDbContext db,
    IConfiguration config,
    CancellationToken ct) =>
{
    if (!IsAdminAuthorized(http, config))
    {
        return Results.Unauthorized();
    }

    var rawKey = TokenSignerService.GenerateLicenseKey();
    var now = DateTimeOffset.UtcNow;
    var entity = new LicenseKeyEntity
    {
        KeyHash = TokenSignerService.HashLicenseKey(rawKey),
        KeyMask = TokenSignerService.MaskKey(rawKey),
        MaxInstallations = Math.Max(1, request.MaxInstallations),
        CreatedAtUtc = now,
        ExpiresAtUtc = now.AddDays(Math.Max(1, request.DurationDays)),
        CustomerReference = request.CustomerReference
    };

    db.LicenseKeys.Add(entity);
    await db.SaveChangesAsync(ct);

    return Results.Ok(new CreateLicenseResponse(entity.Id.ToString("D"), rawKey, entity.ExpiresAtUtc, entity.MaxInstallations));
});

app.MapPost("/api/v1/admin/licenses/revoke", async (
    HttpContext http,
    RevokeLicenseRequest request,
    LicensingDbContext db,
    IConfiguration config,
    CancellationToken ct) =>
{
    if (!IsAdminAuthorized(http, config))
    {
        return Results.Unauthorized();
    }

    var hash = TokenSignerService.HashLicenseKey(request.LicenseKey);
    var entity = await db.LicenseKeys.FirstOrDefaultAsync(l => l.KeyHash == hash, ct);
    if (entity is null)
    {
        return Results.NotFound();
    }

    entity.IsRevoked = true;
    entity.RevocationReason = request.Reason;
    await db.SaveChangesAsync(ct);

    return Results.Ok(new { revoked = true, entity.KeyMask });
});

app.Run();

static bool IsAdminAuthorized(HttpContext http, IConfiguration config)
{
    var expected = config["Licensing:AdminApiKey"] ?? "dev-admin-key";
    return http.Request.Headers.TryGetValue("X-Admin-Api-Key", out var provided) &&
           string.Equals(provided.ToString(), expected, StringComparison.Ordinal);
}

public partial class Program;
