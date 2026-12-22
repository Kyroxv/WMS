using System.Diagnostics;
using System.Text;
using WMS.Core.Entities;
using WMS.Core.Interfaces;
using WMS.Core.Services;

namespace WMS.Infrastructure.Windows;

/// <summary>
/// Exporta ficheiros .rdp e lança o cliente oficial de Ambiente de Trabalho Remoto do Windows (mstsc.exe).
/// </summary>
public sealed class MstscLauncher : IRdpLauncher
{
    private readonly RdpFileBuilder _rdpFileBuilder;

    public MstscLauncher(RdpFileBuilder rdpFileBuilder)
    {
        _rdpFileBuilder = rdpFileBuilder;
    }

    public async Task ExportRdpFileAsync(RdpProfile profile, string filePath, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var content = _rdpFileBuilder.Build(profile);
        // UTF-8 com BOM ou UTF-16 LE é bem aceite pelo mstsc.exe
        await File.WriteAllTextAsync(filePath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), ct);
    }

    public async Task LaunchAsync(RdpProfile profile, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("O cliente oficial mstsc.exe só pode ser executado no Windows.");
        }

        var tempDir = Path.Combine(Path.GetTempPath(), "WMS", "Sessions");
        Directory.CreateDirectory(tempDir);

        var safeFileName = $"wms_{profile.Id:N}.rdp";
        var tempRdpPath = Path.Combine(tempDir, safeFileName);
        await ExportRdpFileAsync(profile, tempRdpPath, ct);

        var mstscPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "mstsc.exe");
        var executable = File.Exists(mstscPath) ? mstscPath : "mstsc.exe";

        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            Arguments = $"\"{tempRdpPath}\"",
            UseShellExecute = true
        };

        Process.Start(startInfo);
    }
}
