using System.IO;
using System.Net.Http;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WMS.Core.Interfaces;
using WMS.Core.Services;
using WMS.Desktop.ViewModels;
using WMS.Infrastructure.Licensing;
using WMS.Infrastructure.Persistence;
using WMS.Infrastructure.Security;
using WMS.Infrastructure.Windows;

namespace WMS.Desktop;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Garante que a base de dados SQLite local existe antes de abrir a janela
        using (var scope = _serviceProvider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WmsDbContext>();
            db.Database.EnsureCreated();
        }

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WMS");
        Directory.CreateDirectory(appDataDir);
        var dbPath = Path.Combine(appDataDir, "wms.db");

        services.AddDbContext<WmsDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"), ServiceLifetime.Transient);

        // Domínio
        services.AddSingleton<ProfileValidator>();
        services.AddSingleton<RdpFileBuilder>();

        // Repositórios
        services.AddTransient<IRdpProfileRepository, RdpProfileRepository>();
        services.AddTransient<IProfileGroupRepository, ProfileGroupRepository>();
        services.AddTransient<IAppSettingsRepository, AppSettingsRepository>();

        // Integração Windows & Segurança
        services.AddSingleton<ILocalDataProtector, DpapiDataProtector>();
        services.AddSingleton<ICredentialVault, WindowsCredentialVault>();
        services.AddSingleton<IRdpLauncher, MstscLauncher>();
        services.AddSingleton<ISystemCompatibilityChecker, WindowsCompatibilityChecker>();

        // Licenciamento
        services.AddSingleton(new LicensingOptions
        {
            ApiBaseUrl = Environment.GetEnvironmentVariable("WMS_LICENSING_API_URL") ?? "https://localhost:5001",
            StorageFilePath = Path.Combine(appDataDir, "license.dat")
        });
        services.AddSingleton<HttpClient>();
        services.AddSingleton<LicenseTokenVerifier>();
        services.AddSingleton<LocalLicenseStore>();
        services.AddSingleton<LicenseService>();
        services.AddSingleton<ILicenseService>(sp => sp.GetRequiredService<LicenseService>());

        // UI / MVVM
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
    }
}
