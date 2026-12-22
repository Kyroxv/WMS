using System.Text;
using System.Text.Json;
using WMS.Infrastructure.Security;

namespace WMS.Infrastructure.Licensing;

public sealed class LocalLicenseRecord
{
    public string InstallationId { get; set; } = Guid.NewGuid().ToString("D");
    public string? SignedToken { get; set; }
    public DateTimeOffset? LastValidatedAtUtc { get; set; }
    public DateTimeOffset LastSeenUtc { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Persiste localmente o estado de licenciamento (incluindo InstallationId e último timestamp UTC)
/// protegido por Windows DPAPI.
/// </summary>
public sealed class LocalLicenseStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ILocalDataProtector _protector;
    private readonly string _filePath;

    public LocalLicenseStore(ILocalDataProtector protector, LicensingOptions options)
    {
        _protector = protector;
        _filePath = options.StorageFilePath;
    }

    public async Task<LocalLicenseRecord> LoadOrCreateAsync(CancellationToken ct = default)
    {
        if (!File.Exists(_filePath))
        {
            var fresh = new LocalLicenseRecord();
            await SaveAsync(fresh, ct);
            return fresh;
        }

        try
        {
            var encrypted = await File.ReadAllBytesAsync(_filePath, ct);
            var plain = _protector.Unprotect(encrypted);
            var json = Encoding.UTF8.GetString(plain);
            var record = JsonSerializer.Deserialize<LocalLicenseRecord>(json, JsonOptions);
            if (record is not null && !string.IsNullOrWhiteSpace(record.InstallationId))
            {
                return record;
            }
        }
        catch
        {
            // Se o ficheiro foi corrompido ou copiado de outra máquina, cria registo novo sem licença.
        }

        var reset = new LocalLicenseRecord();
        await SaveAsync(reset, ct);
        return reset;
    }

    public async Task SaveAsync(LocalLicenseRecord record, CancellationToken ct = default)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(record, JsonOptions);
        var plainBytes = Encoding.UTF8.GetBytes(json);
        var encryptedBytes = _protector.Protect(plainBytes);
        await File.WriteAllBytesAsync(_filePath, encryptedBytes, ct);
    }
}
