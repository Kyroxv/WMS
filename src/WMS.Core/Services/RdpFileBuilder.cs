using System.Globalization;
using System.Text;
using WMS.Core.Entities;
using WMS.Core.Enums;

namespace WMS.Core.Services;

/// <summary>
/// Constrói e interpreta ficheiros .rdp no formato oficial suportado pelo cliente mstsc.exe do Windows.
/// Por segurança, nunca escreve palavras-passe no ficheiro .rdp.
/// </summary>
public sealed class RdpFileBuilder
{
    private readonly ProfileValidator _validator;

    public RdpFileBuilder(ProfileValidator? validator = null)
    {
        _validator = validator ?? new ProfileValidator();
    }

    /// <summary>
    /// Gera o conteúdo textual de um ficheiro .rdp a partir de um <see cref="RdpProfile"/>.
    /// </summary>
    public string Build(RdpProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var validation = _validator.Validate(profile);
        if (!validation.IsValid)
        {
            throw new InvalidOperationException(
                $"Perfil RDP inválido: {string.Join(" ", validation.Errors)}");
        }

        var sb = new StringBuilder();
        AppendLine(sb, $"full address:s:{profile.GetFullAddress()}");
        AppendLine(sb, $"server port:i:{profile.Port.ToString(CultureInfo.InvariantCulture)}");

        var formattedUser = profile.GetFormattedUsername();
        if (!string.IsNullOrWhiteSpace(formattedUser))
        {
            AppendLine(sb, $"username:s:{formattedUser}");
        }

        // 2 = ecrã inteiro, 1 = janela
        AppendLine(sb, $"screen mode id:i:{(profile.UseFullScreen ? 2 : 1)}");
        AppendLine(sb, $"use multimon:i:{(profile.UseAllMonitors ? 1 : 0)}");

        if (!profile.UseFullScreen && profile.DesktopWidth is > 0 && profile.DesktopHeight is > 0)
        {
            AppendLine(sb, $"desktopwidth:i:{profile.DesktopWidth.Value.ToString(CultureInfo.InvariantCulture)}");
            AppendLine(sb, $"desktopheight:i:{profile.DesktopHeight.Value.ToString(CultureInfo.InvariantCulture)}");
        }

        AppendLine(sb, $"session bpp:i:{((int)profile.ColorDepth).ToString(CultureInfo.InvariantCulture)}");
        AppendLine(sb, $"redirectclipboard:i:{(profile.RedirectClipboard ? 1 : 0)}");
        AppendLine(sb, $"redirectprinters:i:{(profile.RedirectPrinters ? 1 : 0)}");
        AppendLine(sb, $"drivestoredirect:s:{(profile.RedirectDrives ? "*" : string.Empty)}");
        AppendLine(sb, $"audiomode:i:{((int)profile.AudioMode).ToString(CultureInfo.InvariantCulture)}");
        AppendLine(sb, $"enablecredsspsupport:i:{(profile.EnableCredSsp ? 1 : 0)}");
        AppendLine(sb, $"authentication level:i:{((int)profile.AuthenticationLevel).ToString(CultureInfo.InvariantCulture)}");
        AppendLine(sb, "prompt for credentials:i:1");

        return sb.ToString();
    }

    /// <summary>
    /// Interpreta o conteúdo de um ficheiro .rdp existente e devolve um <see cref="RdpProfile"/>.
    /// Ignora quaisquer campos de palavra-passe (ex.: password 51) por motivos de segurança.
    /// </summary>
    public RdpProfile Parse(string rdpContent, string defaultName = "Perfil Importado")
    {
        ArgumentNullException.ThrowIfNull(rdpContent);

        var profile = new RdpProfile
        {
            Name = defaultName
        };

        var lines = rdpContent.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            // Formato oficial: <chave>:<tipo>:<valor> (ex.: full address:s:192.168.1.10:3389)
            var firstColon = line.IndexOf(':');
            if (firstColon <= 0)
            {
                continue;
            }

            var secondColon = line.IndexOf(':', firstColon + 1);
            if (secondColon <= firstColon + 1)
            {
                continue;
            }

            var key = line[..firstColon].Trim().ToLowerInvariant();
            var value = line[(secondColon + 1)..].Trim();

            switch (key)
            {
                case "full address":
                    ParseFullAddress(value, profile);
                    break;
                case "server port":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port) && port is >= 1 and <= 65535)
                    {
                        profile.Port = port;
                    }
                    break;
                case "username":
                    profile.Username = string.IsNullOrWhiteSpace(value) ? null : value;
                    break;
                case "screen mode id":
                    profile.UseFullScreen = value == "2";
                    break;
                case "use multimon":
                    profile.UseAllMonitors = value == "1";
                    break;
                case "desktopwidth":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var width))
                    {
                        profile.DesktopWidth = width;
                    }
                    break;
                case "desktopheight":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var height))
                    {
                        profile.DesktopHeight = height;
                    }
                    break;
                case "session bpp":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bpp) &&
                        Enum.IsDefined(typeof(RdpColorDepth), bpp))
                    {
                        profile.ColorDepth = (RdpColorDepth)bpp;
                    }
                    break;
                case "redirectclipboard":
                    profile.RedirectClipboard = value == "1";
                    break;
                case "redirectprinters":
                    profile.RedirectPrinters = value == "1";
                    break;
                case "drivestoredirect":
                    profile.RedirectDrives = !string.IsNullOrWhiteSpace(value);
                    break;
                case "audiomode":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var audio) &&
                        Enum.IsDefined(typeof(RdpAudioRedirectionMode), audio))
                    {
                        profile.AudioMode = (RdpAudioRedirectionMode)audio;
                    }
                    break;
                case "enablecredsspsupport":
                    profile.EnableCredSsp = value == "1";
                    break;
                case "authentication level":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var auth) &&
                        Enum.IsDefined(typeof(RdpAuthenticationLevel), auth))
                    {
                        profile.AuthenticationLevel = (RdpAuthenticationLevel)auth;
                    }
                    break;
            }
        }

        return profile;
    }

    private static void ParseFullAddress(string value, RdpProfile profile)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        // Suporte básico a IPv6 entre parênteses retos [::1]:3390 ou host:porta
        if (value.StartsWith('['))
        {
            var closingBracket = value.IndexOf(']');
            if (closingBracket > 1)
            {
                profile.Host = value[..(closingBracket + 1)];
                if (closingBracket + 2 < value.Length && value[closingBracket + 1] == ':' &&
                    int.TryParse(value[(closingBracket + 2)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v6Port))
                {
                    profile.Port = v6Port;
                }
                return;
            }
        }

        var lastColon = value.LastIndexOf(':');
        if (lastColon > 0 && value.IndexOf(':') == lastColon &&
            int.TryParse(value[(lastColon + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var port))
        {
            profile.Host = value[..lastColon];
            profile.Port = port;
        }
        else
        {
            profile.Host = value;
        }
    }

    private static void AppendLine(StringBuilder sb, string line)
    {
        sb.Append(line);
        sb.Append("\r\n");
    }
}
