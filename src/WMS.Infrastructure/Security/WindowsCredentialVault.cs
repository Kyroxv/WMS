using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using WMS.Core.Interfaces;

namespace WMS.Infrastructure.Security;

/// <summary>
/// Integração oficial com o Windows Credential Manager (advapi32.dll) utilizando o alvo
/// padrão "TERMSRV/&lt;host&gt;" reconhecido nativamente pelo cliente mstsc.exe.
/// </summary>
public sealed class WindowsCredentialVault : ICredentialVault
{
    private const int CredTypeGeneric = 1;
    private const int CredPersistLocalMachine = 2;

    public Task SaveCredentialAsync(string host, string username, string password, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentNullException.ThrowIfNull(password);

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("O Windows Credential Manager só está disponível no Windows.");
        }

        var targetName = BuildTargetName(host);
        var passwordBytes = Encoding.Unicode.GetBytes(password);
        var credentialBlob = Marshal.AllocHGlobal(passwordBytes.Length);

        try
        {
            Marshal.Copy(passwordBytes, 0, credentialBlob, passwordBytes.Length);

            var credential = new NativeCredential
            {
                Type = CredTypeGeneric,
                TargetName = targetName,
                UserName = username.Trim(),
                CredentialBlobSize = (uint)passwordBytes.Length,
                CredentialBlob = credentialBlob,
                Persist = CredPersistLocalMachine,
                Comment = "Gerido pelo WMS"
            };

            if (!CredWriteW(ref credential, 0))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Não foi possível guardar a credencial no Windows Credential Manager.");
            }
        }
        finally
        {
            // Limpa a memória não gerida antes de a libertar
            if (passwordBytes.Length > 0)
            {
                Array.Clear(passwordBytes);
                for (var i = 0; i < passwordBytes.Length; i++)
                {
                    Marshal.WriteByte(credentialBlob, i, 0);
                }
            }

            Marshal.FreeHGlobal(credentialBlob);
        }

        return Task.CompletedTask;
    }

    public Task<bool> HasCredentialAsync(string host, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(host) || !OperatingSystem.IsWindows())
        {
            return Task.FromResult(false);
        }

        var targetName = BuildTargetName(host);
        if (CredReadW(targetName, CredTypeGeneric, 0, out var credPtr))
        {
            CredFree(credPtr);
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    public Task DeleteCredentialAsync(string host, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(host) || !OperatingSystem.IsWindows())
        {
            return Task.CompletedTask;
        }

        var targetName = BuildTargetName(host);
        CredDeleteW(targetName, CredTypeGeneric, 0);
        return Task.CompletedTask;
    }

    public static string BuildTargetName(string host) => $"TERMSRV/{host.Trim()}";

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public uint Flags;
        public uint Type;
        public string TargetName;
        public string? Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string? UserName;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWriteW([In] ref NativeCredential userCredential, [In] uint flags);

    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredReadW(string target, uint type, uint reservedFlag, out IntPtr credentialPtr);

    [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDeleteW(string target, uint type, uint flags);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern void CredFree([In] IntPtr cred);
}
