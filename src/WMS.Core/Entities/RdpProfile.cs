using WMS.Core.Enums;

namespace WMS.Core.Entities;

/// <summary>
/// Representa um perfil de ligação Remote Desktop Protocol (RDP).
/// Por segurança, nunca armazena palavras-passe; as credenciais são geridas exclusivamente
/// através do Windows Credential Manager.
/// </summary>
public sealed class RdpProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 3389;
    public string? Username { get; set; }
    public string? Domain { get; set; }

    public Guid? GroupId { get; set; }
    public ProfileGroup? Group { get; set; }

    // Ecrã
    public bool UseFullScreen { get; set; } = true;
    public int? DesktopWidth { get; set; }
    public int? DesktopHeight { get; set; }
    public bool UseAllMonitors { get; set; }
    public RdpColorDepth ColorDepth { get; set; } = RdpColorDepth.HighestQuality32;

    // Recursos locais
    public bool RedirectClipboard { get; set; } = true;
    public bool RedirectDrives { get; set; }
    public bool RedirectPrinters { get; set; }
    public RdpAudioRedirectionMode AudioMode { get; set; } = RdpAudioRedirectionMode.PlayOnLocalComputer;

    // Segurança
    public bool EnableCredSsp { get; set; } = true;
    public RdpAuthenticationLevel AuthenticationLevel { get; set; } = RdpAuthenticationLevel.WarnMe;

    public string? Notes { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastConnectedAtUtc { get; set; }

    /// <summary>
    /// Devolve o nome de utilizador formatado com domínio (ex.: DOMINIO\utilizador) quando aplicável.
    /// </summary>
    public string? GetFormattedUsername()
    {
        if (string.IsNullOrWhiteSpace(Username))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(Domain) || Username.Contains('\\') || Username.Contains('@'))
        {
            return Username.Trim();
        }

        return $"{Domain.Trim()}\\{Username.Trim()}";
    }

    /// <summary>
    /// Devolve o endereço completo (host ou host:porta quando a porta não é a padrão 3389).
    /// </summary>
    public string GetFullAddress()
    {
        var trimmedHost = Host.Trim();
        return Port == 3389 ? trimmedHost : $"{trimmedHost}:{Port}";
    }
}
