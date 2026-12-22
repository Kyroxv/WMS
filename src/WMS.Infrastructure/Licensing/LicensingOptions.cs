namespace WMS.Infrastructure.Licensing;

public sealed class LicensingOptions
{
    public string ApiBaseUrl { get; set; } = "https://localhost:5001";
    public string PublicKeyPem { get; set; } = string.Empty;
    public int ValidationIntervalHours { get; set; } = 24;
    public int OfflineGraceHours { get; set; } = 72;
    public string StorageFilePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WMS",
        "license.dat");
}
