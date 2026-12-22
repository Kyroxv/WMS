namespace WMS.Core.Entities;

/// <summary>
/// Preferências locais da aplicação WMS (registo único na base de dados local).
/// </summary>
public sealed class AppSettings
{
    public int Id { get; set; } = 1;
    public string? DefaultRdpExportDirectory { get; set; }
    public bool AutoCheckSystemCompatibility { get; set; } = true;
    public string Theme { get; set; } = "System";
    public bool MinimizeToTrayOnLaunch { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
