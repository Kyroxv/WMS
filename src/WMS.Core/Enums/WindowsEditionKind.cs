namespace WMS.Core.Enums;

/// <summary>
/// Edição do Windows detetada para verificação de compatibilidade RDP.
/// </summary>
public enum WindowsEditionKind
{
    Unknown = 0,
    Home = 1,
    Pro = 2,
    Enterprise = 3,
    Education = 4,
    Server = 5
}
