using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Interfaces;
using WMS.Core.Models;
using WMS.Core.Services;
using WMS.Infrastructure.Licensing;

namespace WMS.Desktop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IRdpProfileRepository _profileRepo;
    private readonly IAppSettingsRepository _settingsRepo;
    private readonly ICredentialVault _credentialVault;
    private readonly IRdpLauncher _rdpLauncher;
    private readonly ISystemCompatibilityChecker _compatibilityChecker;
    private readonly LicenseService _licenseService;
    private readonly ProfileValidator _validator;
    private readonly RdpFileBuilder _rdpFileBuilder;

    public ObservableCollection<RdpProfile> Profiles { get; } = [];

    [ObservableProperty]
    private RdpProfile? _selectedProfile;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private string _statusMessage = "Pronto.";

    // Campos do formulário de perfil
    [ObservableProperty] private Guid _editingId;
    [ObservableProperty] private string _editName = string.Empty;
    [ObservableProperty] private string _editHost = string.Empty;
    [ObservableProperty] private int _editPort = 3389;
    [ObservableProperty] private string _editUsername = string.Empty;
    [ObservableProperty] private string _editDomain = string.Empty;
    [ObservableProperty] private bool _editUseFullScreen = true;
    [ObservableProperty] private bool _editUseAllMonitors;
    [ObservableProperty] private bool _editRedirectClipboard = true;
    [ObservableProperty] private bool _editRedirectDrives;
    [ObservableProperty] private bool _editRedirectPrinters;
    [ObservableProperty] private bool _editEnableCredSsp = true;
    [ObservableProperty] private string _editNotes = string.Empty;
    [ObservableProperty] private bool _hasSavedCredential;

    // Diagnóstico do sistema
    [ObservableProperty] private SystemCompatibilityReport? _compatibilityReport;

    // Licenciamento
    [ObservableProperty] private string _installationId = string.Empty;
    [ObservableProperty] private string _licenseKeyInput = string.Empty;
    [ObservableProperty] private LicenseStatusInfo? _licenseStatus;

    // Definições
    [ObservableProperty] private string _defaultExportDirectory = string.Empty;
    [ObservableProperty] private bool _autoCheckCompatibility = true;
    [ObservableProperty] private bool _minimizeToTrayOnLaunch;

    public MainViewModel(
        IRdpProfileRepository profileRepo,
        IAppSettingsRepository settingsRepo,
        ICredentialVault credentialVault,
        IRdpLauncher rdpLauncher,
        ISystemCompatibilityChecker compatibilityChecker,
        LicenseService licenseService,
        ProfileValidator validator,
        RdpFileBuilder rdpFileBuilder)
    {
        _profileRepo = profileRepo;
        _settingsRepo = settingsRepo;
        _credentialVault = credentialVault;
        _rdpLauncher = rdpLauncher;
        _compatibilityChecker = compatibilityChecker;
        _licenseService = licenseService;
        _validator = validator;
        _rdpFileBuilder = rdpFileBuilder;
    }

    public async Task InitializeAsync()
    {
        await LoadProfilesAsync();
        await LoadSettingsAsync();
        InstallationId = await _licenseService.GetInstallationIdAsync();
        LicenseStatus = await _licenseService.GetCurrentStatusAsync();

        if (AutoCheckCompatibility)
        {
            await RunCompatibilityCheckAsync();
        }
    }

    partial void OnSelectedProfileChanged(RdpProfile? value)
    {
        if (value is null)
        {
            return;
        }

        EditingId = value.Id;
        EditName = value.Name;
        EditHost = value.Host;
        EditPort = value.Port;
        EditUsername = value.Username ?? string.Empty;
        EditDomain = value.Domain ?? string.Empty;
        EditUseFullScreen = value.UseFullScreen;
        EditUseAllMonitors = value.UseAllMonitors;
        EditRedirectClipboard = value.RedirectClipboard;
        EditRedirectDrives = value.RedirectDrives;
        EditRedirectPrinters = value.RedirectPrinters;
        EditEnableCredSsp = value.EnableCredSsp;
        EditNotes = value.Notes ?? string.Empty;

        _ = RefreshCredentialStatusAsync(value.Host);
    }

    private async Task RefreshCredentialStatusAsync(string host)
    {
        HasSavedCredential = await _credentialVault.HasCredentialAsync(host);
    }

    [RelayCommand]
    private async Task LoadProfilesAsync()
    {
        var list = string.IsNullOrWhiteSpace(SearchQuery)
            ? await _profileRepo.GetAllAsync()
            : await _profileRepo.SearchAsync(SearchQuery);

        Profiles.Clear();
        foreach (var item in list)
        {
            Profiles.Add(item);
        }

        StatusMessage = $"{Profiles.Count} perfil(is) carregado(s).";
    }

    [RelayCommand]
    private void NewProfile()
    {
        SelectedProfile = null;
        EditingId = Guid.NewGuid();
        EditName = string.Empty;
        EditHost = string.Empty;
        EditPort = 3389;
        EditUsername = string.Empty;
        EditDomain = string.Empty;
        EditUseFullScreen = true;
        EditUseAllMonitors = false;
        EditRedirectClipboard = true;
        EditRedirectDrives = false;
        EditRedirectPrinters = false;
        EditEnableCredSsp = true;
        EditNotes = string.Empty;
        HasSavedCredential = false;
        StatusMessage = "Novo perfil pronto a preencher.";
    }

    [RelayCommand]
    private async Task SaveProfileAsync()
    {
        var profile = BuildProfileFromForm();
        var validation = _validator.Validate(profile);
        if (!validation.IsValid)
        {
            StatusMessage = string.Join(" ", validation.Errors);
            return;
        }

        var existing = await _profileRepo.GetByIdAsync(profile.Id);
        if (existing is null)
        {
            await _profileRepo.AddAsync(profile);
            StatusMessage = $"Perfil '{profile.Name}' criado com sucesso.";
        }
        else
        {
            await _profileRepo.UpdateAsync(profile);
            StatusMessage = $"Perfil '{profile.Name}' atualizado com sucesso.";
        }

        await LoadProfilesAsync();
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id == profile.Id);
    }

    [RelayCommand]
    private async Task DeleteProfileAsync()
    {
        if (SelectedProfile is null)
        {
            StatusMessage = "Selecione um perfil para eliminar.";
            return;
        }

        var id = SelectedProfile.Id;
        var name = SelectedProfile.Name;
        await _profileRepo.DeleteAsync(id);
        NewProfile();
        await LoadProfilesAsync();
        StatusMessage = $"Perfil '{name}' eliminado.";
    }

    [RelayCommand]
    private async Task LaunchProfileAsync()
    {
        var profile = BuildProfileFromForm();
        var validation = _validator.Validate(profile);
        if (!validation.IsValid)
        {
            StatusMessage = string.Join(" ", validation.Errors);
            return;
        }

        try
        {
            await _rdpLauncher.LaunchAsync(profile);
            if (SelectedProfile is not null)
            {
                await _profileRepo.MarkConnectedAsync(SelectedProfile.Id, DateTimeOffset.UtcNow);
            }

            StatusMessage = $"Ligação RDP iniciada para {profile.GetFullAddress()}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Erro ao lançar RDP: {ex.Message}";
        }
    }

    public async Task SaveCredentialAsync(string password)
    {
        if (string.IsNullOrWhiteSpace(EditHost) || string.IsNullOrWhiteSpace(EditUsername))
        {
            StatusMessage = "Preencha o endereço (Host) e o utilizador antes de guardar a credencial.";
            return;
        }

        try
        {
            var profile = BuildProfileFromForm();
            var formattedUser = profile.GetFormattedUsername() ?? EditUsername.Trim();
            await _credentialVault.SaveCredentialAsync(EditHost, formattedUser, password);
            HasSavedCredential = true;
            StatusMessage = $"Credencial guardada de forma segura no Windows Credential Manager para {EditHost}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Erro ao guardar credencial: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DeleteCredentialAsync()
    {
        if (string.IsNullOrWhiteSpace(EditHost))
        {
            return;
        }

        await _credentialVault.DeleteCredentialAsync(EditHost);
        HasSavedCredential = false;
        StatusMessage = $"Credencial removida do Windows Credential Manager para {EditHost}.";
    }

    public async Task ExportRdpToPathAsync(string filePath)
    {
        var profile = BuildProfileFromForm();
        var validation = _validator.Validate(profile);
        if (!validation.IsValid)
        {
            StatusMessage = string.Join(" ", validation.Errors);
            return;
        }

        await _rdpLauncher.ExportRdpFileAsync(profile, filePath);
        StatusMessage = $"Ficheiro .rdp exportado para: {filePath}";
    }

    public async Task ImportRdpFromPathAsync(string filePath)
    {
        var content = await File.ReadAllTextAsync(filePath);
        var defaultName = Path.GetFileNameWithoutExtension(filePath);
        var imported = _rdpFileBuilder.Parse(content, defaultName);
        await _profileRepo.AddAsync(imported);
        await LoadProfilesAsync();
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id == imported.Id);
        StatusMessage = $"Perfil '{imported.Name}' importado de {Path.GetFileName(filePath)}.";
    }

    [RelayCommand]
    private async Task RunCompatibilityCheckAsync()
    {
        CompatibilityReport = await _compatibilityChecker.CheckAsync();
        StatusMessage = "Diagnóstico de compatibilidade atualizado.";
    }

    [RelayCommand]
    private async Task ActivateLicenseAsync()
    {
        LicenseStatus = await _licenseService.ActivateAsync(LicenseKeyInput);
        StatusMessage = LicenseStatus.Message;
    }

    [RelayCommand]
    private async Task ValidateLicenseAsync()
    {
        LicenseStatus = await _licenseService.ValidateAsync(forceOnline: true);
        StatusMessage = LicenseStatus.Message;
    }

    private async Task LoadSettingsAsync()
    {
        var settings = await _settingsRepo.GetAsync();
        DefaultExportDirectory = settings.DefaultRdpExportDirectory ?? string.Empty;
        AutoCheckCompatibility = settings.AutoCheckSystemCompatibility;
        MinimizeToTrayOnLaunch = settings.MinimizeToTrayOnLaunch;
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        await _settingsRepo.SaveAsync(new AppSettings
        {
            DefaultRdpExportDirectory = string.IsNullOrWhiteSpace(DefaultExportDirectory) ? null : DefaultExportDirectory.Trim(),
            AutoCheckSystemCompatibility = AutoCheckCompatibility,
            MinimizeToTrayOnLaunch = MinimizeToTrayOnLaunch
        });
        StatusMessage = "Definições guardadas com sucesso.";
    }

    private RdpProfile BuildProfileFromForm() => new()
    {
        Id = EditingId == Guid.Empty ? Guid.NewGuid() : EditingId,
        Name = EditName.Trim(),
        Host = EditHost.Trim(),
        Port = EditPort,
        Username = string.IsNullOrWhiteSpace(EditUsername) ? null : EditUsername.Trim(),
        Domain = string.IsNullOrWhiteSpace(EditDomain) ? null : EditDomain.Trim(),
        UseFullScreen = EditUseFullScreen,
        UseAllMonitors = EditUseAllMonitors,
        ColorDepth = RdpColorDepth.HighestQuality32,
        RedirectClipboard = EditRedirectClipboard,
        RedirectDrives = EditRedirectDrives,
        RedirectPrinters = EditRedirectPrinters,
        AudioMode = RdpAudioRedirectionMode.PlayOnLocalComputer,
        EnableCredSsp = EditEnableCredSsp,
        AuthenticationLevel = RdpAuthenticationLevel.WarnMe,
        Notes = string.IsNullOrWhiteSpace(EditNotes) ? null : EditNotes.Trim()
    };
}
