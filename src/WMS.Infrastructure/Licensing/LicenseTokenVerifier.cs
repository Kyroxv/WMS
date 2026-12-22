using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WMS.Licensing.Contracts.Dtos;

namespace WMS.Infrastructure.Licensing;

/// <summary>
/// Verifica tokens de licença assinados digitalmente com ECDSA P-256 usando apenas a chave pública.
/// Formato do token: base64url(payloadJson).base64url(signature)
/// </summary>
public sealed class LicenseTokenVerifier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public SignedLicensePayload? VerifyAndDecode(string signedToken, string publicKeyPem)
    {
        if (string.IsNullOrWhiteSpace(signedToken) || string.IsNullOrWhiteSpace(publicKeyPem))
        {
            return null;
        }

        var parts = signedToken.Split('.');
        if (parts.Length != 2)
        {
            return null;
        }

        try
        {
            var payloadBytes = Base64UrlDecode(parts[0]);
            var signatureBytes = Base64UrlDecode(parts[1]);

            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(publicKeyPem);

            var isValidSignature = ecdsa.VerifyData(payloadBytes, signatureBytes, HashAlgorithmName.SHA256);
            if (!isValidSignature)
            {
                return null;
            }

            var json = Encoding.UTF8.GetString(payloadBytes);
            return JsonSerializer.Deserialize<SignedLicensePayload>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }

        return Convert.FromBase64String(padded);
    }
}
