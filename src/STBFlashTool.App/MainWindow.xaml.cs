using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using STBFlashTool.App.Models;
using STBFlashTool.App.Services;

namespace STBFlashTool.App;

public partial class MainWindow : Window
{
    private readonly UsbScanner _usbScanner = new();
    private readonly DriverScanner _driverScanner = new();
    private readonly DriverPackageInspector _driverInspector = new();
    private readonly PlatformToolsRunner _runner = new();
    private readonly BoardAssessmentService _boardAssessment = new();
    private readonly DetectionLogger _logger;
    private readonly ObservableCollection<UsbDeviceInfo> _devices = new();

    private string ToolsDirectory => Path.Combine(AppContext.BaseDirectory, "platform-tools");

    public MainWindow()
    {
        InitializeComponent();
        DevicesGrid.ItemsSource = _devices;
        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinsMediatama", "STBFlashTool", "logs");
        _logger = new DetectionLogger(dataDirectory);
        Append("INFO", "STB Flash Tool started. Diagnostic-only mode; flashing is disabled.");
    }

    private async void ScanUsb_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync("USB", async () =>
        {
            var result = await _usbScanner.ScanAsync();
            _devices.Clear();
            foreach (var device in result) _devices.Add(device);

            var summary = result.Count == 0
                ? "Windows tidak menemukan USB PnP device. Ini belum membuktikan STB mati: periksa kabel data, port USB, suplai daya, dan kondisi board."
                : $"Windows mendeteksi {result.Count} USB PnP device. Periksa Hardware ID dan status driver; deteksi PnP tidak berarti ADB/Fastboot aktif.";
            Append("USB", summary);
            await _logger.WriteAsync("USB", summary);
        });
    }

    private async void ScanDriver_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync("DRIVER", async () =>
        {
            var result = await _driverScanner.ScanProblemDevicesAsync();
            _devices.Clear();
            foreach (var device in result) _devices.Add(device);
            Append("DRIVER", $"Problem devices found: {result.Count}.");
            await _logger.WriteAsync("DRIVER", $"Problem devices found: {result.Count}.");
        });
    }

    private async void ScanAdb_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync("ADB", async () =>
        {
            var path = Path.Combine(ToolsDirectory, "adb.exe");
            var output = await _runner.RunAsync(path, ["devices", "-l"], TimeSpan.FromSeconds(12));
            Append("ADB", output);
            await _logger.WriteAsync("ADB", output);
        });
    }

    private async void ScanFastboot_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync("FASTBOOT", async () =>
        {
            var path = Path.Combine(ToolsDirectory, "fastboot.exe");
            var output = await _runner.RunAsync(path, ["devices", "-l"], TimeSpan.FromSeconds(12));
            Append("FASTBOOT", output);
            await _logger.WriteAsync("FASTBOOT", output);
        });
    }

    private async void DriverStore_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync("DRIVER STORE", async () =>
        {
            var output = await _driverInspector.ListThirdPartyDriversAsync();
            Append("DRIVER STORE", output);
            await _logger.WriteAsync("DRIVER STORE", "Driver Store enumeration completed.");
        });
    }

    private void ServiceJobs_Click(object sender, RoutedEventArgs e)
    {
        var window = new ServiceJobWindow { Owner = this };
        window.ShowDialog();
    }

    private async void AssessBoard_Click(object sender, RoutedEventArgs e)
    {
        var symptom = (SymptomBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Unspecified";
        var assessment = _boardAssessment.Assess(
            ModelBox.Text, BoardRevisionBox.Text, SocBox.Text, RamBox.Text, EmmcBox.Text, symptom);

        BoardAssessmentText.Text = assessment.Status;
        BoardAssessmentText.Foreground = assessment.IsIdentityComplete
            ? System.Windows.Media.Brushes.LightGreen
            : System.Windows.Media.Brushes.Orange;

        Append("BOARD", assessment.Details);
        await _logger.WriteAsync("BOARD", assessment.Details);
    }

    private async Task RunSafeAsync(string category, Func<Task> action)
    {
        SetButtonsEnabled(false);
        try { await action(); }
        catch (Exception ex)
        {
            Append("ERROR", $"{category}: {ex.Message}");
            try { await _logger.WriteAsync("ERROR", $"{category}: {ex}"); }
            catch { /* Logging failure must not crash the UI. */ }
            MessageBox.Show(this, ex.Message, $"{category} error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { SetButtonsEnabled(true); }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        ScanUsbButton.IsEnabled = enabled;
        ScanDriverButton.IsEnabled = enabled;
        ScanAdbButton.IsEnabled = enabled;
        ScanFastbootButton.IsEnabled = enabled;
        DriverStoreButton.IsEnabled = enabled;
        AssessBoardButton.IsEnabled = enabled;
        ServiceJobsButton.IsEnabled = enabled;
    }

    private void Append(string category, string message)
    {
        OutputBox.AppendText($"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] [{category}] {message}{Environment.NewLine}");
        OutputBox.ScrollToEnd();
    }
}