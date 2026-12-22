using System.Runtime.Versioning;
using System.ServiceProcess;
using Microsoft.Win32;
using WMS.Core.Enums;
using WMS.Core.Interfaces;
using WMS.Core.Models;

namespace WMS.Infrastructure.Windows;

/// <summary>
/// Verifica de forma estritamente passiva (apenas leitura) a compatibilidade do sistema
/// Windows com as funcionalidades oficiais de Ambiente de Trabalho Remoto (RDP).
/// </summary>
public sealed class WindowsCompatibilityChecker : ISystemCompatibilityChecker
{
    public Task<SystemCompatibilityReport> CheckAsync(CancellationToken ct = default)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Task.FromResult(new SystemCompatibilityReport(
                OsVersion: Environment.OSVersion.VersionString,
                Edition: WindowsEditionKind.Unknown,
                IsRdpClientAvailable: false,
                IsRdpHostSupported: false,
                IsRdpHostEnabled: false,
                IsTermServiceRunning: false,
                IsNlaEnabled: false,
                Warnings: ["A verificação nativa de compatibilidade RDP só está disponível em Windows."]));
        }

        return Task.FromResult(CheckWindows());
    }

    [SupportedOSPlatform("windows")]
    private static SystemCompatibilityReport CheckWindows()
    {
        var warnings = new List<string>();
        var osVersion = Environment.OSVersion.VersionString;

        var editionId = ReadRegistryString(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            "EditionID") ?? string.Empty;

        var productName = ReadRegistryString(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
            "ProductName");

        if (!string.IsNullOrWhiteSpace(productName))
        {
            osVersion = $"{productName} ({Environment.OSVersion.Version})";
        }

        var edition = ParseEdition(editionId);
        var mstscPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "mstsc.exe");
        var isRdpClientAvailable = File.Exists(mstscPath);

        var isRdpHostSupported = edition is WindowsEditionKind.Pro
            or WindowsEditionKind.Enterprise
            or WindowsEditionKind.Education
            or WindowsEditionKind.Server;

        var denyConnections = ReadRegistryInt(
            Registry.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\Terminal Server",
            "fDenyTSConnections");
        var isRdpHostEnabled = denyConnections == 0;

        var userAuth = ReadRegistryInt(
            Registry.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp",
            "UserAuthentication");
        var isNlaEnabled = userAuth == 1;

        var isTermServiceRunning = CheckTermServiceRunning();

        if (!isRdpClientAvailable)
        {
            warnings.Add("O cliente oficial de Ambiente de Trabalho Remoto (mstsc.exe) não foi encontrado em System32.");
        }

        if (edition == WindowsEditionKind.Home)
        {
            warnings.Add("Windows Home suporta ligar-se a outros computadores (cliente RDP), mas não suporta oficialmente receber ligações RDP (servidor).");
        }
        else if (isRdpHostSupported && !isRdpHostEnabled)
        {
            warnings.Add("O Ambiente de Trabalho Remoto (servidor) está desativado nas definições do Windows.");
        }

        if (isRdpHostSupported && isRdpHostEnabled && !isNlaEnabled)
        {
            warnings.Add("A Autenticação ao Nível da Rede (NLA) não está ativa. Recomenda-se ativá-la nas definições do Windows para maior segurança.");
        }

        return new SystemCompatibilityReport(
            OsVersion: osVersion,
            Edition: edition,
            IsRdpClientAvailable: isRdpClientAvailable,
            IsRdpHostSupported: isRdpHostSupported,
            IsRdpHostEnabled: isRdpHostEnabled,
            IsTermServiceRunning: isTermServiceRunning,
            IsNlaEnabled: isNlaEnabled,
            Warnings: warnings.AsReadOnly());
    }

    internal static WindowsEditionKind ParseEdition(string editionId)
    {
        if (string.IsNullOrWhiteSpace(editionId))
        {
            return WindowsEditionKind.Unknown;
        }

        if (editionId.Contains("Server", StringComparison.OrdinalIgnoreCase))
        {
            return WindowsEditionKind.Server;
        }

        if (editionId.Contains("Enterprise", StringComparison.OrdinalIgnoreCase))
        {
            return WindowsEditionKind.Enterprise;
        }

        if (editionId.Contains("Education", StringComparison.OrdinalIgnoreCase))
        {
            return WindowsEditionKind.Education;
        }

        if (editionId.Contains("Professional", StringComparison.OrdinalIgnoreCase) ||
            editionId.Contains("Pro", StringComparison.OrdinalIgnoreCase))
        {
            return WindowsEditionKind.Pro;
        }

        if (editionId.Contains("Core", StringComparison.OrdinalIgnoreCase) ||
            editionId.Contains("Home", StringComparison.OrdinalIgnoreCase))
        {
            return WindowsEditionKind.Home;
        }

        return WindowsEditionKind.Unknown;
    }

    [SupportedOSPlatform("windows")]
    private static string? ReadRegistryString(RegistryKey root, string subKeyPath, string valueName)
    {
        try
        {
            using var key = root.OpenSubKey(subKeyPath, writable: false);
            return key?.GetValue(valueName)?.ToString();
        }
        catch
        {
            return null;
        }
    }

    [SupportedOSPlatform("windows")]
    private static int? ReadRegistryInt(RegistryKey root, string subKeyPath, string valueName)
    {
        try
        {
            using var key = root.OpenSubKey(subKeyPath, writable: false);
            var value = key?.GetValue(valueName);
            return value is int intVal ? intVal : null;
        }
        catch
        {
            return null;
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool CheckTermServiceRunning()
    {
        try
        {
            using var service = new ServiceController("TermService");
            return service.Status == ServiceControllerStatus.Running;
        }
        catch
        {
            return false;
        }
    }
}
