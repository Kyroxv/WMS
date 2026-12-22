namespace WMS.Core.Enums;

/// <summary>
/// Política de autenticação do servidor RDP (authentication level).
/// </summary>
public enum RdpAuthenticationLevel
{
    /// <summary>Ligar sem aviso se a autenticação do servidor falhar.</summary>
    ConnectWithoutWarning = 0,

    /// <summary>Não ligar se a autenticação do servidor falhar.</summary>
    DoNotConnect = 1,

    /// <summary>Avisar o utilizador se a autenticação do servidor falhar.</summary>
    WarnMe = 2
}
