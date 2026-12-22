using WMS.Core.Entities;
using WMS.Core.Models;

namespace WMS.Core.Services;

/// <summary>
/// Valida perfis RDP antes de os guardar ou gerar ficheiros .rdp.
/// Inclui proteção contra injeção de quebras de linha em campos exportados para .rdp.
/// </summary>
public sealed class ProfileValidator
{
    public ValidationResult Validate(RdpProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(profile.Name))
        {
            errors.Add("O nome do perfil é obrigatório.");
        }
        else if (profile.Name.Trim().Length > 120)
        {
            errors.Add("O nome do perfil não pode exceder 120 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(profile.Host))
        {
            errors.Add("O endereço (host/IP) é obrigatório.");
        }
        else
        {
            var host = profile.Host.Trim();
            if (ContainsLineBreak(host) || host.Any(char.IsWhiteSpace))
            {
                errors.Add("O endereço (host/IP) contém caracteres inválidos.");
            }
        }

        if (profile.Port is < 1 or > 65535)
        {
            errors.Add("A porta RDP deve estar entre 1 e 65535.");
        }

        if (!string.IsNullOrEmpty(profile.Username) && ContainsLineBreak(profile.Username))
        {
            errors.Add("O nome de utilizador contém caracteres inválidos.");
        }

        if (!string.IsNullOrEmpty(profile.Domain) && ContainsLineBreak(profile.Domain))
        {
            errors.Add("O domínio contém caracteres inválidos.");
        }

        if (!profile.UseFullScreen)
        {
            if (profile.DesktopWidth is not null && profile.DesktopWidth is < 640 or > 7680)
            {
                errors.Add("A largura do ecrã deve estar entre 640 e 7680 píxeis.");
            }

            if (profile.DesktopHeight is not null && profile.DesktopHeight is < 480 or > 4320)
            {
                errors.Add("A altura do ecrã deve estar entre 480 e 4320 píxeis.");
            }
        }

        return new ValidationResult(errors);
    }

    private static bool ContainsLineBreak(string value) =>
        value.Contains('\r') || value.Contains('\n');
}
