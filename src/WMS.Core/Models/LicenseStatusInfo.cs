using WMS.Core.Enums;

namespace WMS.Core.Models;

/// <summary>
/// Informação resumida do estado atual da licença para apresentação na UI.
/// </summary>
public sealed record LicenseStatusInfo(
    LicenseState State,
    string? LicenseKeyMask,
    DateTimeOffset? ExpiresAtUtc,
    DateTimeOffset? LastValidatedAtUtc,
    DateTimeOffset? OfflineGraceEndsAtUtc,
    string Message)
{
    public bool IsUsable => State is LicenseState.Valid or LicenseState.OfflineGracePeriod;
}
