using WMS.Core.Models;

namespace WMS.Core.Interfaces;

/// <summary>
/// Contrato para ativação, validação periódica (24h) e gestão de tolerância offline (72h) da licença.
/// </summary>
public interface ILicenseService
{
    Task<LicenseStatusInfo> GetCurrentStatusAsync(CancellationToken ct = default);
    Task<LicenseStatusInfo> ActivateAsync(string licenseKey, CancellationToken ct = default);
    Task<LicenseStatusInfo> ValidateAsync(bool forceOnline = false, CancellationToken ct = default);
}
