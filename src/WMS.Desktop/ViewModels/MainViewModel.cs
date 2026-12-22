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

    // Navegação lateral
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsProfilesSection))]
    [NotifyPropertyChangedFor(nameof(IsDiagnosticsSection))]
    [NotifyPropertyChangedFor(nameof(IsLicenseSection))]
    [NotifyPropertyChangedFor(nameof(IsSettingsSection))]
    [NotifyPropertyChangedFor(nameof(IsHelpSection))]
    private string _activeSection = "Profiles";

    public bool IsProfilesSection => ActiveSection == "Profiles";
    public bool IsDiagnosticsSection => ActiveSection == "Diagnostics";
    public bool IsLicenseSection => ActiveSection == "License";
    public bool IsSettingsSection => ActiveSection == "Settings";
    public bool IsHelpSection => ActiveSection == "Help";

    [ObservableProperty]
    private RdpProfile? _selectedProfile;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private string _statusMessage = "Pronto.";

    [ObservableProperty]
    private bool _isStatusError;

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

    // Definições e Temas
    public IReadOnlyList<string> AvailableThemes => Services.ThemeManager.AvailableThemes;
    public string AppVersion => typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
    public string AppDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WMS");

    [ObservableProperty] private string _selectedTheme = "Obsidian";
    [ObservableProperty] private string _defaultExportDirectory = string.Empty;
    [ObservableProperty] private bool _autoCheckCompatibility = true;
    [ObservableProperty] private bool _minimizeToTrayOnLaunch;

    partial void OnSelectedThemeChanged(string value)
    {
        Services.ThemeManager.ApplyTheme(value);
    }

    [RelayCommand]
    private void CycleTheme()
    {
        var themes = AvailableThemes;
        var currentIndex = themes.ToList().IndexOf(SelectedTheme);
        SelectedTheme = themes[(currentIndex + 1) % themes.Count];
        SetStatus($"Tema alterado para '{SelectedTheme}'.");
    }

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

    [RelayCommand]
    private void Navigate(string section)
    {
        if (!string.IsNullOrWhiteSpace(section))
        {
            ActiveSection = section;
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        _ = LoadProfilesAsync();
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

    private void SetStatus(string message, bool isError = false)
    {
        StatusMessage = message;
        IsStatusError = isError;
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

        SetStatus($"{Profiles.Count} perfil(is) disponível(eis).");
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
        SetStatus("Preencha os dados do novo perfil e clique em Guardar.");
    }

    [RelayCommand]
    private async Task SaveProfileAsync()
    {
        var profile = BuildProfileFromForm();
        var validation = _validator.Validate(profile);
        if (!validation.IsValid)
        {
            SetStatus(string.Join(" ", validation.Errors), isError: true);
            return;
        }

        var existing = await _profileRepo.GetByIdAsync(profile.Id);
        if (existing is null)
        {
            await _profileRepo.AddAsync(profile);
            SetStatus($"Perfil '{profile.Name}' criado com sucesso.");
        }
        else
        {
            await _profileRepo.UpdateAsync(profile);
            SetStatus($"Perfil '{profile.Name}' atualizado com sucesso.");
        }

        await LoadProfilesAsync();
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id == profile.Id);
    }

    [RelayCommand]
    private async Task DeleteProfileAsync()
    {
        if (SelectedProfile is null)
        {
            SetStatus("Selecione um perfil na lista para eliminar.", isError: true);
            return;
        }

        var id = SelectedProfile.Id;
        var name = SelectedProfile.Name;
        await _profileRepo.DeleteAsync(id);
        NewProfile();
        await LoadProfilesAsync();
        SetStatus($"Perfil '{name}' eliminado.");
    }

    [RelayCommand]
    private async Task LaunchProfileAsync()
    {
        var profile = BuildProfileFromForm();
        var validation = _validator.Validate(profile);
        if (!validation.IsValid)
        {
            SetStatus(string.Join(" ", validation.Errors), isError: true);
            return;
        }

        try
        {
            await _rdpLauncher.LaunchAsync(profile);
            if (SelectedProfile is not null)
            {
                await _profileRepo.MarkConnectedAsync(SelectedProfile.Id, DateTimeOffset.UtcNow);
            }

            SetStatus($"Ligação RDP iniciada para {profile.GetFullAddress()}.");
        }
        catch (Exception ex)
        {
            SetStatus($"Erro ao lançar RDP: {ex.Message}", isError: true);
        }
    }

    public async Task SaveCredentialAsync(string password)
    {
        if (string.IsNullOrWhiteSpace(EditHost) || string.IsNullOrWhiteSpace(EditUsername))
        {
            SetStatus("Preencha o Endereço (Host) e o Utilizador antes de guardar a credencial.", isError: true);
            return;
        }

        if (string.IsNullOrEmpty(password))
        {
            SetStatus("Introduza a palavra-passe antes de guardar no Cofre Windows.", isError: true);
            return;
        }

        try
        {
            var profile = BuildProfileFromForm();
            var formattedUser = profile.GetFormattedUsername() ?? EditUsername.Trim();
            await _credentialVault.SaveCredentialAsync(EditHost, formattedUser, password);
            HasSavedCredential = true;
            SetStatus($"Credencial guardada de forma segura no Windows Credential Manager para {EditHost}.");
        }
        catch (Exception ex)
        {
            SetStatus($"Erro ao guardar credencial: {ex.Message}", isError: true);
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
        SetStatus($"Credencial removida do Cofre Windows para {EditHost}.");
    }

    public async Task ExportRdpToPathAsync(string filePath)
    {
        var profile = BuildProfileFromForm();
        var validation = _validator.Validate(profile);
        if (!validation.IsValid)
        {
            SetStatus(string.Join(" ", validation.Errors), isError: true);
            return;
        }

        await _rdpLauncher.ExportRdpFileAsync(profile, filePath);
        SetStatus($"Ficheiro .rdp exportado para: {filePath}");
    }

    public async Task ImportRdpFromPathAsync(string filePath)
    {
        var content = await File.ReadAllTextAsync(filePath);
        var defaultName = Path.GetFileNameWithoutExtension(filePath);
        var imported = _rdpFileBuilder.Parse(content, defaultName);
        await _profileRepo.AddAsync(imported);
        await LoadProfilesAsync();
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id == imported.Id);
        SetStatus($"Perfil '{imported.Name}' importado com sucesso.");
    }

    [RelayCommand]
    private async Task RunCompatibilityCheckAsync()
    {
        CompatibilityReport = await _compatibilityChecker.CheckAsync();
        SetStatus("Diagnóstico de compatibilidade atualizado.");
    }

    [RelayCommand]
    private async Task ActivateLicenseAsync()
    {
        LicenseStatus = await _licenseService.ActivateAsync(LicenseKeyInput);
        SetStatus(LicenseStatus.Message, isError: !LicenseStatus.IsUsable);
    }

    [RelayCommand]
    private async Task ValidateLicenseAsync()
    {
        LicenseStatus = await _licenseService.ValidateAsync(forceOnline: true);
        SetStatus(LicenseStatus.Message, isError: !LicenseStatus.IsUsable);
    }

    private async Task LoadSettingsAsync()
    {
        var settings = await _settingsRepo.GetAsync();
        DefaultExportDirectory = settings.DefaultRdpExportDirectory ?? string.Empty;
        AutoCheckCompatibility = settings.AutoCheckSystemCompatibility;
        MinimizeToTrayOnLaunch = settings.MinimizeToTrayOnLaunch;
        SelectedTheme = Services.ThemeManager.AvailableThemes.Contains(settings.Theme)
            ? settings.Theme
            : "Claro";
        Services.ThemeManager.ApplyTheme(SelectedTheme);
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        await _settingsRepo.SaveAsync(new AppSettings
        {
            DefaultRdpExportDirectory = string.IsNullOrWhiteSpace(DefaultExportDirectory) ? null : DefaultExportDirectory.Trim(),
            AutoCheckSystemCompatibility = AutoCheckCompatibility,
            MinimizeToTrayOnLaunch = MinimizeToTrayOnLaunch,
            Theme = SelectedTheme
        });
        SetStatus($"Definições e tema '{SelectedTheme}' guardados com sucesso.");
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
