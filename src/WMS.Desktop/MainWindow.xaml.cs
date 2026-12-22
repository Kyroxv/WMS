using System.Windows;
using Microsoft.Win32;
using WMS.Desktop.ViewModels;

namespace WMS.Desktop;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.InitializeAsync();
    }

    private async void OnSaveCredentialClick(object sender, RoutedEventArgs e)
    {
        var password = CredentialPasswordBox.Password;
        CredentialPasswordBox.Clear();
        await _viewModel.SaveCredentialAsync(password);
    }

    private async void OnExportRdpClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Ficheiros RDP (*.rdp)|*.rdp",
            DefaultExt = ".rdp",
            FileName = string.IsNullOrWhiteSpace(_viewModel.EditName) ? "ligacao.rdp" : $"{_viewModel.EditName}.rdp"
        };

        if (dialog.ShowDialog() == true)
        {
            await _viewModel.ExportRdpToPathAsync(dialog.FileName);
        }
    }

    private async void OnImportRdpClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Ficheiros RDP (*.rdp)|*.rdp"
        };

        if (dialog.ShowDialog() == true)
        {
            await _viewModel.ImportRdpFromPathAsync(dialog.FileName);
        }
    }
}