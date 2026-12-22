using WMS.Core.Enums;

namespace WMS.Core.Models;

/// <summary>
/// Relatório de compatibilidade do sistema Windows com funcionalidades oficiais de RDP.
/// </summary>
public sealed record SystemCompatibilityReport(
    string OsVersion,
    WindowsEditionKind Edition,
    bool IsRdpClientAvailable,
    bool IsRdpHostSupported,
    bool IsRdpHostEnabled,
    bool IsTermServiceRunning,
    bool IsNlaEnabled,
    IReadOnlyList<string> Warnings);
