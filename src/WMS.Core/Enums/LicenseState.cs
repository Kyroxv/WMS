namespace WMS.Core.Enums;

/// <summary>
/// Estado atual da licença local do WMS.
/// </summary>
public enum LicenseState
{
    Unlicensed = 0,
    Valid = 1,
    OfflineGracePeriod = 2,
    Expired = 3,
    Revoked = 4,
    ClockTampered = 5
}
