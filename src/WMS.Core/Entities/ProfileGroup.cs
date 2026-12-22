namespace WMS.Core.Entities;

/// <summary>
/// Grupo lógico para organizar perfis de ligação RDP (ex.: "Trabalho", "Servidores", "Casa").
/// </summary>
public sealed class ProfileGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<RdpProfile> Profiles { get; set; } = [];
}
