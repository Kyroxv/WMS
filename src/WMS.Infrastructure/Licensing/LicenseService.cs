using System.Net.Http.Json;
using WMS.Core.Enums;
using WMS.Core.Interfaces;
using WMS.Core.Models;
using WMS.Licensing.Contracts.Dtos;

namespace WMS.Infrastructure.Licensing;

/// <summary>
/// Serviço cliente de licenciamento: ativação online, validação periódica (24h),
/// tolerância offline (72h) e deteção de recuo do relógio do sistema.
/// </summary>
public sealed class LicenseService : ILicenseService
{
    private readonly HttpClient _httpClient;
    private readonly LocalLicenseStore _store;
    private readonly LicenseTokenVerifier _verifier;
    private readonly LicensingOptions _options;
    private readonly TimeProvider _timeProvider;

    public LicenseService(
        HttpClient httpClient,
        LocalLicenseStore store,
        LicenseTokenVerifier verifier,
        LicensingOptions options,
        TimeProvider? timeProvider = null)
    {
        _httpClient = httpClient;
        _store = store;
        _verifier = verifier;
        _options = options;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<string> GetInstallationIdAsync(CancellationToken ct = default)
    {
        var record = await _store.LoadOrCreateAsync(ct);
        return record.InstallationId;
    }

    public async Task<LicenseStatusInfo> GetCurrentStatusAsync(CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();
        var record = await _store.LoadOrCreateAsync(ct);

        if (string.IsNullOrWhiteSpace(record.SignedToken))
        {
            return new LicenseStatusInfo(
                LicenseState.Unlicensed,
                null,
                null,
                null,
                null,
                "Nenhuma licença ativa nesta instalação.");
        }

        // Proteção contra recuo significativo do relógio (tolerância de 5 minutos para ajustes NTP)
        if (now < record.LastSeenUtc.AddMinutes(-5))
        {
            return new LicenseStatusInfo(
                LicenseState.ClockTampered,
                null,
                null,
                record.LastValidatedAtUtc,
                null,
                "Foi detetado um recuo no relógio do sistema. É necessária validação online.");
        }

        record.LastSeenUtc = now;
        await _store.SaveAsync(record, ct);

        var payload = _verifier.VerifyAndDecode(record.SignedToken, _options.PublicKeyPem);
        if (payload is null || !string.Equals(payload.InstallationId, record.InstallationId, StringComparison.Ordinal))
        {
            return new LicenseStatusInfo(
                LicenseState.Unlicensed,
                null,
                null,
                null,
                null,
                "Token de licença inválido ou não corresponde a esta instalação.");
        }

        if (payload.IsRevoked)
        {
            return new LicenseStatusInfo(
                LicenseState.Revoked,
                payload.LicenseKeyMask,
                payload.ExpiresAtUtc,
                record.LastValidatedAtUtc,
                null,
                "Esta licença foi revogada.");
        }

        if (now >= payload.ExpiresAtUtc)
        {
            return new LicenseStatusInfo(
                LicenseState.Expired,
                payload.LicenseKeyMask,
                payload.ExpiresAtUtc,
                record.LastValidatedAtUtc,
                null,
                "A licença expirou.");
        }

        if (now <= payload.NextValidationDueUtc)
        {
            return new LicenseStatusInfo(
                LicenseState.Valid,
                payload.LicenseKeyMask,
                payload.ExpiresAtUtc,
                record.LastValidatedAtUtc,
                payload.OfflineGraceUntilUtc,
                "Licença ativa e válida.");
        }

        if (now <= payload.OfflineGraceUntilUtc)
        {
            return new LicenseStatusInfo(
                LicenseState.OfflineGracePeriod,
                payload.LicenseKeyMask,
                payload.ExpiresAtUtc,
                record.LastValidatedAtUtc,
                payload.OfflineGraceUntilUtc,
                $"Em período de tolerância offline até {payload.OfflineGraceUntilUtc.LocalDateTime:g}.");
        }

        return new LicenseStatusInfo(
            LicenseState.Expired,
            payload.LicenseKeyMask,
            payload.ExpiresAtUtc,
            record.LastValidatedAtUtc,
            payload.OfflineGraceUntilUtc,
            "Período de tolerância offline (72h) ultrapassado. Ligue-se à Internet para validar.");
    }

    public async Task<LicenseStatusInfo> ActivateAsync(string licenseKey, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(licenseKey))
        {
            return new LicenseStatusInfo(
                LicenseState.Unlicensed, null, null, null, null, "Introduza uma chave de licença válida.");
        }

        var record = await _store.LoadOrCreateAsync(ct);
        var request = new ActivateLicenseRequest(
            LicenseKey: licenseKey.Trim(),
            InstallationId: record.InstallationId,
            AppVersion: typeof(LicenseService).Assembly.GetName().Version?.ToString() ?? "1.0.0",
            OsPlatform: OperatingSystem.IsWindows() ? "Windows" : Environment.OSVersion.Platform.ToString());

        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"{_options.ApiBaseUrl.TrimEnd('/')}/api/v1/licenses/activate",
                request,
                ct);

            var body = await response.Content.ReadFromJsonAsync<LicenseTokenResponse>(ct);
            if (body is null || !body.Success || string.IsNullOrWhiteSpace(body.SignedToken))
            {
                return new LicenseStatusInfo(
                    LicenseState.Unlicensed,
                    null,
                    null,
                    null,
                    null,
                    body?.Message ?? $"Falha na ativação (HTTP {(int)response.StatusCode}).");
            }

            record.SignedToken = body.SignedToken;
            record.LastValidatedAtUtc = _timeProvider.GetUtcNow();
            record.LastSeenUtc = _timeProvider.GetUtcNow();
            await _store.SaveAsync(record, ct);

            return await GetCurrentStatusAsync(ct);
        }
        catch (Exception ex)
        {
            return new LicenseStatusInfo(
                LicenseState.Unlicensed,
                null,
                null,
                null,
                null,
                $"Não foi possível contactar o servidor de licenciamento: {ex.Message}");
        }
    }

    public async Task<LicenseStatusInfo> ValidateAsync(bool forceOnline = false, CancellationToken ct = default)
    {
        var current = await GetCurrentStatusAsync(ct);
        if (!forceOnline && current.State == LicenseState.Valid)
        {
            return current;
        }

        var record = await _store.LoadOrCreateAsync(ct);
        if (string.IsNullOrWhiteSpace(record.SignedToken))
        {
            return current;
        }

        var request = new ValidateLicenseRequest(
            InstallationId: record.InstallationId,
            CurrentToken: record.SignedToken,
            AppVersion: typeof(LicenseService).Assembly.GetName().Version?.ToString() ?? "1.0.0");

        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"{_options.ApiBaseUrl.TrimEnd('/')}/api/v1/licenses/validate",
                request,
                ct);

            var body = await response.Content.ReadFromJsonAsync<LicenseTokenResponse>(ct);
            if (body is null)
            {
                return current;
            }

            if (body.Success && !string.IsNullOrWhiteSpace(body.SignedToken))
            {
                record.SignedToken = body.SignedToken;
                record.LastValidatedAtUtc = _timeProvider.GetUtcNow();
                record.LastSeenUtc = _timeProvider.GetUtcNow();
                await _store.SaveAsync(record, ct);
                return await GetCurrentStatusAsync(ct);
            }

            if (string.Equals(body.ErrorCode, "LICENSE_REVOKED", StringComparison.OrdinalIgnoreCase))
            {
                return new LicenseStatusInfo(
                    LicenseState.Revoked, current.LicenseKeyMask, current.ExpiresAtUtc,
                    record.LastValidatedAtUtc, null, body.Message ?? "Licença revogada.");
            }

            return new LicenseStatusInfo(
                LicenseState.Expired, current.LicenseKeyMask, current.ExpiresAtUtc,
                record.LastValidatedAtUtc, null, body.Message ?? "Licença inválida ou expirada.");
        }
        catch
        {
            // Sem Internet: mantém o estado local (incluindo tolerância offline de 72h)
            return current;
        }
    }
}
