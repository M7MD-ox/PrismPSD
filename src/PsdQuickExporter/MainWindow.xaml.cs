using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using PsdQuickExporter.Services;

namespace PsdQuickExporter;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<PsdFileItem> _files = [];
    private readonly PsdExportService _exportService = new();
    private CancellationTokenSource? _exportCts;
    private string? _lastOpenFolder;
    private bool _isDarkMode = true;
    private bool _isInitializing = true;

    private static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PrismPSD",
        "settings.json");

    public MainWindow(string[] startupArgs)
    {
        InitializeComponent();
        FileListBox.ItemsSource = _files;
        LoadUserSettings();
        _isInitializing = false;
        AddPaths(startupArgs);
        UpdateFileCount();
        UpdateExportButtonState();
        UpdateSendToButtonCaption();
        UpdatePresetSummary();
    }

    public void AddPaths(IEnumerable<string> paths)
    {
        var addedAny = false;
        foreach (var path in PsdExportService.CollectPsdFiles(paths))
        {
            if (_files.Any(f => string.Equals(f.FullPath, path, StringComparison.OrdinalIgnoreCase)))
                continue;

            _files.Add(new PsdFileItem(path));
            addedAny = true;
        }

        UpdateFileCount();
        UpdateExportButtonState();

        if (addedAny && ReadyToggle.IsChecked == true && _exportCts is null)
            _ = RunExportAsync();
    }

    private void UpdateFileCount()
    {
        FileCountLabel.Text = _files.Count == 1 ? "1 file" : $"{_files.Count} files";
        EmptyStatePanel.Visibility = _files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateExportButtonState() =>
        ExportButton.IsEnabled = _files.Count > 0 && _exportCts is null;

    private void UpdateSendToButtonCaption() =>
        SendToButton.Content = SendToInstaller.IsInstalled()
            ? "Installed ✓"
            : "Install Right-Click";

    private void UpdatePresetSummary()
    {
        if (ActivePresetLabel is null)
            return;

        var formatText = SelectedFormat() switch
        {
            ExportFormat.Png => "PNG Lossless",
            ExportFormat.Both => $"JPG {(int)JpgQualitySlider.Value}% + PNG",
            _ => $"JPG {(int)JpgQualitySlider.Value}%"
        };

        var destText = CustomFolderRadio.IsChecked == true && !string.IsNullOrWhiteSpace(CustomFolderTextBox.Text)
            ? Path.GetFileName(CustomFolderTextBox.Text.TrimEnd(Path.DirectorySeparatorChar))
            : "Same folder";

        ActivePresetLabel.Text = $"{formatText} • {destText}";
    }

    private ExportFormat SelectedFormat()
    {
        if (PngRadio.IsChecked == true)
            return ExportFormat.Png;
        if (BothRadio.IsChecked == true)
            return ExportFormat.Both;
        return ExportFormat.Jpg;
    }

    private ExportOptions BuildExportOptions()
    {
        var customDir = CustomFolderRadio.IsChecked == true
            ? CustomFolderTextBox.Text.Trim()
            : null;

        if (string.IsNullOrWhiteSpace(customDir))
            customDir = null;

        return new ExportOptions(
            SelectedFormat(),
            (int)JpgQualitySlider.Value,
            customDir);
    }

    private void SetExportingUi(bool isExporting)
    {
        ExportLoadingPanel.Visibility = isExporting ? Visibility.Visible : Visibility.Collapsed;

        PngRadio.IsEnabled = !isExporting;
        JpgRadio.IsEnabled = !isExporting;
        BothRadio.IsEnabled = !isExporting;
        JpgQualitySlider.IsEnabled = !isExporting && (JpgRadio.IsChecked == true || BothRadio.IsChecked == true);
        SameFolderRadio.IsEnabled = !isExporting;
        CustomFolderRadio.IsEnabled = !isExporting;
        CustomFolderTextBox.IsEnabled = !isExporting && CustomFolderRadio.IsChecked == true;
        BrowseFolderButton.IsEnabled = !isExporting && CustomFolderRadio.IsChecked == true;
        AddFilesButton.IsEnabled = !isExporting;
        ClearFilesButton.IsEnabled = !isExporting;
        FileListBox.IsEnabled = !isExporting;
        SendToButton.IsEnabled = !isExporting;
        SettingsButton.IsEnabled = !isExporting;
        ReadyToggle.IsEnabled = !isExporting;

        if (isExporting)
        {
            ExportProgressBar.IsIndeterminate = true;
            ExportProgressBar.Value = 0;
            ExportProgressPercentLabel.Text = "0%";
            ExportProgressStatusLabel.Text = "Preparing export...";
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) =>
        Close();

    private void ThemeRadio_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || DarkThemeRadio is null || LightThemeRadio is null)
            return;

        ApplyTheme(DarkThemeRadio.IsChecked == true);
        SaveUserSettings();
    }

    private void ApplyTheme(bool dark)
    {
        _isDarkMode = dark;

        if (AppLogoImage is not null)
        {
            var logoUri = dark
                ? "pack://application:,,,/Assets/logo-dark.png"
                : "pack://application:,,,/Assets/logo-light.png";
            AppLogoImage.Source = new BitmapImage(new Uri(logoUri, UriKind.Absolute));
        }

        if (DarkThemeRadio is not null && LightThemeRadio is not null)
        {
            DarkThemeRadio.IsChecked = dark;
            LightThemeRadio.IsChecked = !dark;
        }

        if (dark)
        {
            SetBrush("ShellBgStart", "#0D0F17");
            SetBrush("CardBg", "#141722");
            SetBrush("InnerBg", "#0E1018");
            SetBrush("ControlBg", "#1D2131");
            SetBrush("ControlHover", "#272C40");
            SetBrush("SegmentActiveBg", "#252B40");
            SetBrush("LoadingBg", "#111F36");
            SetBrush("TextPrimary", "#F5F5F7");
            SetBrush("TextSecondary", "#8E93A6");
        }
        else
        {
            SetBrush("ShellBgStart", "#F2F4F8");
            SetBrush("CardBg", "#FFFFFF");
            SetBrush("InnerBg", "#F5F7FA");
            SetBrush("ControlBg", "#E6EAF2");
            SetBrush("ControlHover", "#D9DFEB");
            SetBrush("SegmentActiveBg", "#FFFFFF");
            SetBrush("LoadingBg", "#E4EEFF");
            SetBrush("TextPrimary", "#1D1D1F");
            SetBrush("TextSecondary", "#6E6E73");
        }
    }

    private void LoadUserSettings()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
                return;

            var json = File.ReadAllText(SettingsFilePath);
            var settings = JsonSerializer.Deserialize<UserSettings>(json);
            if (settings is null)
                return;

            ApplyTheme(settings.IsDarkMode);
            JpgQualitySlider.Value = Math.Clamp(settings.JpgQuality, 50, 100);
            ReadyToggle.IsChecked = settings.ReadyMode;

            switch (settings.Format)
            {
                case nameof(ExportFormat.Png):
                    PngRadio.IsChecked = true;
                    break;
                case nameof(ExportFormat.Both):
                    BothRadio.IsChecked = true;
                    break;
                default:
                    JpgRadio.IsChecked = true;
                    break;
            }
        }
        catch
        {
            // Ignore corrupted settings file and keep defaults.
        }
    }

    private void SaveUserSettings()
    {
        if (_isInitializing)
            return;

        try
        {
            var dir = Path.GetDirectoryName(SettingsFilePath)!;
            Directory.CreateDirectory(dir);
            var settings = new UserSettings(
                _isDarkMode,
                SelectedFormat().ToString(),
                (int)JpgQualitySlider.Value,
                ReadyToggle.IsChecked == true);
            File.WriteAllText(SettingsFilePath, JsonSerializer.Serialize(settings));
        }
        catch
        {
            // Ignore settings write failures.
        }
    }

    private sealed record UserSettings(bool IsDarkMode, string Format, int JpgQuality, bool ReadyMode);

    private void SetBrush(string key, string hex) =>
        Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var showSettings = SettingsViewGrid.Visibility != Visibility.Visible;
        SettingsViewGrid.Visibility = showSettings ? Visibility.Visible : Visibility.Collapsed;
        MainViewGrid.Visibility = showSettings ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SettingsDoneButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsViewGrid.Visibility = Visibility.Collapsed;
        MainViewGrid.Visibility = Visibility.Visible;
        UpdatePresetSummary();
        SaveUserSettings();
    }

    private void ReadyToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (EmptyHintLabel is null || StatusLabel is null)
            return;

        var isReady = ReadyToggle.IsChecked == true;
        EmptyHintLabel.Text = isReady
            ? "Ready ON — dropped PSDs export automatically"
            : "Enable Ready for instant auto-export";

        SaveUserSettings();

        if (isReady && _files.Count > 0 && _exportCts is null)
            _ = RunExportAsync();
    }

    private void FormatRadio_Changed(object sender, RoutedEventArgs e)
    {
        if (_exportCts is not null || JpgRadio is null || BothRadio is null || JpgQualitySlider is null)
            return;

        var jpgSelected = JpgRadio.IsChecked == true || BothRadio.IsChecked == true;
        JpgQualitySlider.IsEnabled = jpgSelected;
        UpdatePresetSummary();
    }

    private void JpgQualitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (JpgQualityLabel is null)
            return;

        JpgQualityLabel.Text = $"{(int)JpgQualitySlider.Value}%";
        UpdatePresetSummary();
    }

    private void CustomFolderRadio_Changed(object sender, RoutedEventArgs e)
    {
        if (_exportCts is not null || CustomFolderRadio is null || CustomFolderPanel is null)
            return;

        var useCustom = CustomFolderRadio.IsChecked == true;
        CustomFolderPanel.Visibility = useCustom ? Visibility.Visible : Visibility.Collapsed;
        UpdatePresetSummary();
    }

    private void AddFilesButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "Photoshop Files (*.psd)|*.psd"
        };

        if (dialog.ShowDialog() == true)
            AddPaths(dialog.FileNames);
    }

    private void ClearFilesButton_Click(object sender, RoutedEventArgs e)
    {
        _files.Clear();
        UpdateFileCount();
        UpdateExportButtonState();
        StatusLabel.Text = string.Empty;
    }

    private void Window_DragEnter(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;

        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            return;

        if (e.Data.GetData(DataFormats.FileDrop) is string[] dropped)
            AddPaths(dropped);
    }

    private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog();
        if (!string.IsNullOrWhiteSpace(CustomFolderTextBox.Text) && Directory.Exists(CustomFolderTextBox.Text))
            dialog.InitialDirectory = CustomFolderTextBox.Text;

        if (dialog.ShowDialog() == true)
        {
            CustomFolderTextBox.Text = dialog.FolderName;
            UpdatePresetSummary();
        }
    }

    private async void ExportButton_Click(object sender, RoutedEventArgs e) =>
        await RunExportAsync();

    private async Task RunExportAsync()
    {
        if (_files.Count == 0 || _exportCts is not null)
            return;

        var options = BuildExportOptions();
        if (CustomFolderRadio.IsChecked == true && string.IsNullOrWhiteSpace(options.CustomOutputDirectory))
        {
            MessageBox.Show(
                "Please select a custom output folder or choose 'Same folder as source'.",
                "Output Folder",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var paths = _files.Select(f => f.FullPath).ToList();
        _exportCts = new CancellationTokenSource();
        ExportButton.IsEnabled = false;
        OpenFolderButton.IsEnabled = false;
        SetExportingUi(true);
        StatusLabel.Text = "Exporting...";

        var batchStopwatch = Stopwatch.StartNew();
        var progress = new Progress<BatchProgress>(p =>
        {
            if (p.Total <= 0)
                return;

            if (ExportProgressBar.IsIndeterminate)
                ExportProgressBar.IsIndeterminate = false;

            var percent = (int)Math.Round(p.Completed * 100.0 / p.Total);
            ExportProgressBar.Value = percent;
            ExportProgressPercentLabel.Text = $"{percent}%";
            ExportProgressStatusLabel.Text = $"Exporting {p.Completed} of {p.Total}...";
            StatusLabel.Text = $"Exporting {p.Completed}/{p.Total}...";
        });

        try
        {
            var results = await _exportService.ExportBatchAsync(
                paths,
                options,
                progress,
                _exportCts.Token);

            batchStopwatch.Stop();
            var successes = results.Count(r => r.Success);
            var failures = results.Count(r => !r.Success);
            var elapsedSeconds = batchStopwatch.Elapsed.TotalSeconds;

            ExportProgressBar.IsIndeterminate = false;
            ExportProgressBar.Value = 100;
            ExportProgressPercentLabel.Text = "100%";
            ExportProgressStatusLabel.Text = failures > 0
                ? $"Done: {successes} exported, {failures} failed"
                : $"Done: {successes} exported";

            StatusLabel.Text = failures > 0
                ? $"Done: {successes} exported, {failures} failed ({elapsedSeconds:F2}s)"
                : $"Exported {successes} {(successes == 1 ? "file" : "files")} in {elapsedSeconds:F2}s";

            if (failures > 0)
            {
                var errors = string.Join(
                    Environment.NewLine,
                    results.Where(r => !r.Success).Select(r => $"{Path.GetFileName(r.SourcePath)}: {r.ErrorMessage}"));
                MessageBox.Show(errors, "Some files failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (ReadyToggle.IsChecked == true)
            {
                _files.Clear();
                UpdateFileCount();
            }

            _lastOpenFolder = ResolveFolderToOpen(options, results);
            OpenFolderButton.IsEnabled = _lastOpenFolder is not null
                && Directory.Exists(_lastOpenFolder);
        }
        catch (OperationCanceledException)
        {
            StatusLabel.Text = "Export cancelled.";
            ExportProgressStatusLabel.Text = "Cancelled";
        }
        finally
        {
            _exportCts.Dispose();
            _exportCts = null;
            SetExportingUi(false);
            UpdateExportButtonState();
        }
    }

    private static string? ResolveFolderToOpen(ExportOptions options, IReadOnlyList<ExportResult> results)
    {
        if (!string.IsNullOrWhiteSpace(options.CustomOutputDirectory))
            return options.CustomOutputDirectory;

        var firstOutput = results
            .SelectMany(r => r.OutputPaths)
            .FirstOrDefault();

        if (firstOutput is not null)
            return Path.GetDirectoryName(firstOutput);

        var firstSource = results.FirstOrDefault(r => r.Success)?.SourcePath;
        return firstSource is not null ? Path.GetDirectoryName(firstSource) : null;
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastOpenFolder) || !Directory.Exists(_lastOpenFolder))
            return;

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = _lastOpenFolder,
            UseShellExecute = true
        });
    }

    private void SendToButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SendToInstaller.Install();
            UpdateSendToButtonCaption();
            MessageBox.Show(
                "PrismPSD is now integrated with Windows Explorer:\n\n• Send To → PrismPSD\n• Right-click .psd → Export with PrismPSD\n• Open With → PrismPSD",
                "Right-Click Installed",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Installation Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private sealed class PsdFileItem(string fullPath)
    {
        public string FullPath { get; } = fullPath;

        public string DisplayName => Path.GetFileName(FullPath);

        public string Tooltip => FullPath;
    }
}
