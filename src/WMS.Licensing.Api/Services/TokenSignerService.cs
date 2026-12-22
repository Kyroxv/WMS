using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WMS.Licensing.Contracts.Dtos;

namespace WMS.Licensing.Api.Services;

/// <summary>
/// Assina tokens de licença com ECDSA P-256 (chave privada apenas no servidor).
/// </summary>
public sealed class TokenSignerService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ECDsa _ecdsa;

    public string PublicKeyPem { get; }

    public TokenSignerService(IConfiguration configuration)
    {
        _ecdsa = ECDsa.Create();
        var privateKeyPem = configuration["Licensing:PrivateKeyPem"];
        if (!string.IsNullOrWhiteSpace(privateKeyPem))
        {
            _ecdsa.ImportFromPem(privateKeyPem);
        }
        else
        {
            // Em ambiente local/desenvolvimento gera chave efémera P-256 automaticamente.
            _ecdsa.GenerateKey(ECCurve.NamedCurves.nistP256);
        }

        PublicKeyPem = _ecdsa.ExportSubjectPublicKeyInfoPem();
    }

    public string Sign(SignedLicensePayload payload)
    {
        var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, JsonOptions));
        var signature = _ecdsa.SignData(jsonBytes, HashAlgorithmName.SHA256);
        return $"{Base64UrlEncode(jsonBytes)}.{Base64UrlEncode(signature)}";
    }

    public static string HashLicenseKey(string licenseKey)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(licenseKey.Trim().ToUpperInvariant()));
        return Convert.ToHexString(bytes);
    }

    public static string GenerateLicenseKey()
    {
        Span<byte> random = stackalloc byte[12];
        RandomNumberGenerator.Fill(random);
        var hex = Convert.ToHexString(random);
        return $"WMS-{hex[0..4]}-{hex[4..8]}-{hex[8..12]}-{hex[12..16]}";
    }

    public static string MaskKey(string licenseKey)
    {
        var trimmed = licenseKey.Trim().ToUpperInvariant();
        return trimmed.Length >= 4 ? $"WMS-****-{trimmed[^4..]}" : "WMS-****";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public void Dispose() => _ecdsa.Dispose();
}
