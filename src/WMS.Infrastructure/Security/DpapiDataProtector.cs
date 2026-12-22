using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace WMS.Infrastructure.Security;

/// <summary>
/// Protege dados sensíveis locais (como o estado de licença) usando Windows DPAPI
/// ligado ao utilizador atual do Windows.
/// </summary>
public interface ILocalDataProtector
{
    byte[] Protect(byte[] plainBytes);
    byte[] Unprotect(byte[] protectedBytes);
}

public sealed class DpapiDataProtector : ILocalDataProtector
{
    private static readonly byte[] Entropy = "WMS.LocalProtection.v1"u8.ToArray();

    public byte[] Protect(byte[] plainBytes)
    {
        ArgumentNullException.ThrowIfNull(plainBytes);

        if (OperatingSystem.IsWindows())
        {
            return ProtectWindows(plainBytes);
        }

        // Em ambientes não-Windows (ex.: testes CI em Linux), devolve cópia sem DPAPI.
        return [.. plainBytes];
    }

    public byte[] Unprotect(byte[] protectedBytes)
    {
        ArgumentNullException.ThrowIfNull(protectedBytes);

        if (OperatingSystem.IsWindows())
        {
            return UnprotectWindows(protectedBytes);
        }

        return [.. protectedBytes];
    }

    [SupportedOSPlatform("windows")]
    private static byte[] ProtectWindows(byte[] data) =>
        ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser);

    [SupportedOSPlatform("windows")]
    private static byte[] UnprotectWindows(byte[] data) =>
        ProtectedData.Unprotect(data, Entropy, DataProtectionScope.CurrentUser);
}
