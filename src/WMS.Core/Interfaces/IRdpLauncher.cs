using WMS.Core.Entities;

namespace WMS.Core.Interfaces;

/// <summary>
/// Contrato para lançar o cliente oficial de RDP do Windows (mstsc.exe) e exportar ficheiros .rdp.
/// </summary>
public interface IRdpLauncher
{
    Task LaunchAsync(RdpProfile profile, CancellationToken ct = default);
    Task ExportRdpFileAsync(RdpProfile profile, string filePath, CancellationToken ct = default);
}
