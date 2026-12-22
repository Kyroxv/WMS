namespace WMS.Licensing.Api.Entities;

public sealed class LicenseKeyEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string KeyHash { get; set; } = string.Empty;
    public string KeyMask { get; set; } = string.Empty;
    public int MaxInstallations { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public string? RevocationReason { get; set; }
    public string? CustomerReference { get; set; }

    public ICollection<InstallationActivationEntity> Activations { get; set; } = [];
}

public sealed class InstallationActivationEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LicenseKeyId { get; set; }
    public LicenseKeyEntity? LicenseKey { get; set; }
    public string InstallationId { get; set; } = string.Empty;
    public string AppVersion { get; set; } = string.Empty;
    public string OsPlatform { get; set; } = string.Empty;
    public DateTimeOffset ActivatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastValidatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
