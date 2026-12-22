using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Services;
using WMS.Infrastructure.Licensing;
using WMS.Infrastructure.Persistence;
using WMS.Infrastructure.Security;
using WMS.Infrastructure.Windows;
using WMS.Licensing.Contracts.Dtos;

namespace WMS.Infrastructure.Tests;

public sealed class InfrastructureTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Repositories_CrudAndSearch_WorkWithSqlite()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<WmsDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new WmsDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var groupRepo = new ProfileGroupRepository(db);
        var profileRepo = new RdpProfileRepository(db);
        var settingsRepo = new AppSettingsRepository(db);

        var group = new ProfileGroup { Name = "Servidores", Description = "Produção" };
        await groupRepo.AddAsync(group);

        var profile = new RdpProfile
        {
            Name = "DC-01",
            Host = "10.10.0.5",
            Port = 3389,
            Username = "admin",
            GroupId = group.Id
        };
        await profileRepo.AddAsync(profile);

        var all = await profileRepo.GetAllAsync();
        Assert.Single(all);
        Assert.Equal("Servidores", all[0].Group?.Name);

        var found = await profileRepo.SearchAsync("10.10.0.5");
        Assert.Single(found);

        await settingsRepo.SaveAsync(new AppSettings { Theme = "Dark", MinimizeToTrayOnLaunch = true });
        var loadedSettings = await settingsRepo.GetAsync();
        Assert.Equal("Dark", loadedSettings.Theme);
        Assert.True(loadedSettings.MinimizeToTrayOnLaunch);
    }

    [Fact]
    public async Task MstscLauncher_ExportRdpFileAsync_WritesValidFile()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"wms_test_{Guid.NewGuid():N}.rdp");
        try
        {
            var launcher = new MstscLauncher(new RdpFileBuilder());
            var profile = new RdpProfile { Name = "Teste", Host = "192.168.1.50", Port = 3389 };

            await launcher.ExportRdpFileAsync(profile, tempFile);

            Assert.True(File.Exists(tempFile));
            var text = await File.ReadAllTextAsync(tempFile);
            Assert.Contains("full address:s:192.168.1.50", text);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public async Task LicenseService_ValidAndOfflineGrace_BehaveAsExpected()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKeyPem = ecdsa.ExportSubjectPublicKeyInfoPem();

        var tempLicensePath = Path.Combine(Path.GetTempPath(), $"wms_lic_{Guid.NewGuid():N}.dat");
        try
        {
            var options = new LicensingOptions
            {
                PublicKeyPem = publicKeyPem,
                StorageFilePath = tempLicensePath
            };

            var store = new LocalLicenseStore(new DpapiDataProtector(), options);
            var record = await store.LoadOrCreateAsync();

            var now = new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);
            var payload = new SignedLicensePayload(
                LicenseId: "LIC-001",
                LicenseKeyMask: "WMS-****-1234",
                InstallationId: record.InstallationId,
                IssuedAtUtc: now,
                ExpiresAtUtc: now.AddDays(30),
                NextValidationDueUtc: now.AddHours(24),
                OfflineGraceUntilUtc: now.AddHours(72),
                IsRevoked: false);

            record.SignedToken = SignPayload(payload, ecdsa);
            record.LastValidatedAtUtc = now;
            record.LastSeenUtc = now;
            await store.SaveAsync(record);

            var verifier = new LicenseTokenVerifier();

            // Dentro das 24h -> Valid
            var serviceAt12h = new LicenseService(new HttpClient(), store, verifier, options, new FixedTimeProvider(now.AddHours(12)));
            var status12h = await serviceAt12h.GetCurrentStatusAsync();
            Assert.Equal(LicenseState.Valid, status12h.State);
            Assert.True(status12h.IsUsable);

            // Entre 24h e 72h -> OfflineGracePeriod
            var serviceAt48h = new LicenseService(new HttpClient(), store, verifier, options, new FixedTimeProvider(now.AddHours(48)));
            var status48h = await serviceAt48h.GetCurrentStatusAsync();
            Assert.Equal(LicenseState.OfflineGracePeriod, status48h.State);
            Assert.True(status48h.IsUsable);

            // Recuo do relógio -> ClockTampered
            var serviceBackInTime = new LicenseService(new HttpClient(), store, verifier, options, new FixedTimeProvider(now.AddHours(10)));
            var statusTampered = await serviceBackInTime.GetCurrentStatusAsync();
            Assert.Equal(LicenseState.ClockTampered, statusTampered.State);
            Assert.False(statusTampered.IsUsable);
        }
        finally
        {
            if (File.Exists(tempLicensePath))
            {
                File.Delete(tempLicensePath);
            }
        }
    }

    private static string SignPayload(SignedLicensePayload payload, ECDsa ecdsa)
    {
        var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, JsonOptions));
        var signature = ecdsa.SignData(jsonBytes, HashAlgorithmName.SHA256);
        return $"{Base64UrlEncode(jsonBytes)}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
