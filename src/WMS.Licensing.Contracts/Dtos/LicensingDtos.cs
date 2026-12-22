namespace WMS.Licensing.Contracts.Dtos;

/// <summary>
/// Pedido de ativação inicial de uma chave de licença para uma instalação específica.
/// Por privacidade, nunca inclui credenciais RDP, IPs remotos nem histórico de ligações.
/// </summary>
public sealed record ActivateLicenseRequest(
    string LicenseKey,
    string InstallationId,
    string AppVersion,
    string OsPlatform);

/// <summary>
/// Pedido de validação periódica (a cada 24h) de uma instalação já ativada.
/// </summary>
public sealed record ValidateLicenseRequest(
    string InstallationId,
    string CurrentToken,
    string AppVersion);

/// <summary>
/// Payload assinado digitalmente pelo servidor (ECDSA P-256) e verificado localmente pelo cliente.
/// </summary>
public sealed record SignedLicensePayload(
    string LicenseId,
    string LicenseKeyMask,
    string InstallationId,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset NextValidationDueUtc,
    DateTimeOffset OfflineGraceUntilUtc,
    bool IsRevoked);

/// <summary>
/// Resposta dos endpoints de ativação e validação contendo o token assinado (base64url.payload.signature).
/// </summary>
public sealed record LicenseTokenResponse(
    bool Success,
    string? SignedToken,
    string? ErrorCode,
    string? Message);

/// <summary>
/// Pedido administrativo para criação de uma nova chave de licença.
/// </summary>
public sealed record CreateLicenseRequest(
    int DurationDays,
    int MaxInstallations = 1,
    string? CustomerReference = null);

/// <summary>
/// Resposta administrativa após criação de uma nova chave de licença.
/// </summary>
public sealed record CreateLicenseResponse(
    string LicenseId,
    string LicenseKey,
    DateTimeOffset ExpiresAtUtc,
    int MaxInstallations);

/// <summary>
/// Pedido administrativo para revogação de uma licença.
/// </summary>
public sealed record RevokeLicenseRequest(
    string LicenseKey,
    string? Reason = null);
