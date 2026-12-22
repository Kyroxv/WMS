namespace WMS.Core.Enums;

/// <summary>
/// Modo de redirecionamento de áudio na sessão RDP (audiomode).
/// </summary>
public enum RdpAudioRedirectionMode
{
    PlayOnLocalComputer = 0,
    PlayOnRemoteComputer = 1,
    DoNotPlay = 2
}
