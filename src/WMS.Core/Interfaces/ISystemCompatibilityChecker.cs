using WMS.Core.Models;

namespace WMS.Core.Interfaces;

/// <summary>
/// Contrato para verificação passiva (apenas leitura) da compatibilidade RDP do sistema Windows.
/// </summary>
public interface ISystemCompatibilityChecker
{
    Task<SystemCompatibilityReport> CheckAsync(CancellationToken ct = default);
}
