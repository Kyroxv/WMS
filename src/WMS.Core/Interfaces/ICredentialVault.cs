namespace WMS.Core.Interfaces;

/// <summary>
/// Contrato para armazenamento seguro de credenciais RDP (ex.: Windows Credential Manager).
/// Nunca expõe palavras-passe em texto simples na base de dados local.
/// </summary>
public interface ICredentialVault
{
    Task SaveCredentialAsync(string host, string username, string password, CancellationToken ct = default);
    Task<bool> HasCredentialAsync(string host, CancellationToken ct = default);
    Task DeleteCredentialAsync(string host, CancellationToken ct = default);
}
