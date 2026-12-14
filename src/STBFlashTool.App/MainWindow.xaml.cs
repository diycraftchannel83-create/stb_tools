using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using STBFlashTool.App.Models;
using STBFlashTool.App.Services;

namespace STBFlashTool.App;

public partial class MainWindow : Window
{
    private readonly UsbScanner _usbScanner = new();
    private readonly DriverScanner _driverScanner = new();
    private readonly DriverPackageInspector _driverInspector = new();
    private readonly DriverInstaller _driverInstaller = new();
    private string? _selectedDriverInf;
    private readonly PlatformToolsRunner _runner = new();
    private readonly BoardAssessmentService _boardAssessment = new();
    private readonly FirmwareCompatibilityChecker _firmwareChecker = new();
    private readonly DetectionLogger _logger;
    private readonly ObservableCollection<UsbDeviceInfo> _devices = new();

    private string _lastAdbOutput = "Not checked";
    private string _lastFastbootOutput = "Not checked";
    private string _lastBoardDetails = "Not assessed";
    private string _lastFirmwareCheck = "Not checked";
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

    private void BrowseDriver_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select an official vendor driver INF package",
            Filter = "Windows driver INF (*.inf)|*.inf",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;
        _selectedDriverInf = dialog.FileName;
        DriverInfPathBox.Text = dialog.FileName;
        DriverInstallStatusText.Text = "PACKAGE SELECTED — signature validation pending";
        DriverInstallStatusText.Foreground = System.Windows.Media.Brushes.Orange;
        Append("DRIVER", $"Selected INF package: {dialog.FileName}");
    }

    private async void InstallDriver_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_selectedDriverInf))
        {
            MessageBox.Show(this, "Pilih file INF dari paket driver resmi terlebih dahulu.",
                "Driver Manager", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(this,
            "Windows akan memeriksa paket dan mencoba memasang driver untuk perangkat yang cocok. " +
            "Pastikan paket berasal dari vendor resmi dan sesuai VID/PID serta model STB. Lanjutkan?",
            "Confirm driver installation", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        await RunSafeAsync("DRIVER INSTALL", async () =>
        {
            DriverInstallStatusText.Text = "VALIDATING PACKAGE...";
            var result = await _driverInstaller.InstallAsync(_selectedDriverInf);
            DriverInstallStatusText.Text = result;
            DriverInstallStatusText.Foreground = System.Windows.Media.Brushes.LightGreen;
            Append("DRIVER INSTALL", result);
            await _logger.WriteAsync("DRIVER INSTALL", result);
            var scan = await _usbScanner.ScanAsync();
            _devices.Clear();
            foreach (var device in scan) _devices.Add(device);
            Append("DRIVER", $"Post-install USB rescan completed: {scan.Count} device(s).");
        });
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
                : $"Windows mendeteksi {result.Count} USB PnP device. Deteksi PnP tidak berarti ADB/Fastboot aktif.";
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
            _lastAdbOutput = await _runner.RunAsync(path, ["devices", "-l"], TimeSpan.FromSeconds(12));
            Append("ADB", _lastAdbOutput);
            await _logger.WriteAsync("ADB", _lastAdbOutput);
        });
    }

    private async void ScanFastboot_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync("FASTBOOT", async () =>
        {
            var path = Path.Combine(ToolsDirectory, "fastboot.exe");
            _lastFastbootOutput = await _runner.RunAsync(path, ["devices", "-l"], TimeSpan.FromSeconds(12));
            Append("FASTBOOT", _lastFastbootOutput);
            await _logger.WriteAsync("FASTBOOT", _lastFastbootOutput);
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

    private async void AssessBoard_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync("BOARD", async () =>
        {
            var symptom = (SymptomBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Unspecified";
            var assessment = _boardAssessment.Assess(
                ModelBox.Text, BoardRevisionBox.Text, SocBox.Text, RamBox.Text, EmmcBox.Text, symptom);

            BoardAssessmentText.Text = assessment.Status;
            BoardAssessmentText.Foreground = assessment.IsIdentityComplete
                ? System.Windows.Media.Brushes.LightGreen
                : System.Windows.Media.Brushes.Orange;
            _lastBoardDetails = assessment.Details;
            Append("BOARD", assessment.Details);
            await _logger.WriteAsync("BOARD", assessment.Details);
        });
    }

    private async void CheckFirmware_Click(object sender, RoutedEventArgs e)
    {
        await RunSafeAsync("FIRMWARE METADATA", async () =>
        {
            var result = _firmwareChecker.Compare(
                ModelBox.Text, BoardRevisionBox.Text, SocBox.Text, RamBox.Text, EmmcBox.Text,
                FirmwareModelBox.Text, FirmwareBoardBox.Text, FirmwareSocBox.Text,
                FirmwareRamBox.Text, FirmwareEmmcBox.Text);

            _lastFirmwareCheck = result.Details;
            FirmwareCheckText.Text = result.Status;
            FirmwareCheckText.Foreground = result.IsExactMetadataMatch
                ? System.Windows.Media.Brushes.LightGreen
                : System.Windows.Media.Brushes.Orange;
            Append("FIRMWARE METADATA", result.Details);
            await _logger.WriteAsync("FIRMWARE METADATA", result.Details);
        });
    }

    private async void ExportReport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Title = "Export STB Diagnostic Report",
                FileName = $"STB-Diagnostic-{DateTime.Now:yyyyMMdd-HHmmss}",
                Filter = "JSON report (*.json)|*.json|Text report (*.txt)|*.txt",
                DefaultExt = ".json",
                AddExtension = true
            };
            if (dialog.ShowDialog(this) != true) return;

            var symptom = (SymptomBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Unspecified";
            var report = new
            {
                Application = "STB Flash Tool — Wins Mediatama",
                ReportedAt = DateTimeOffset.Now,
                Mode = "Diagnostic only — firmware flashing disabled",
                Board = new
                {
                    Model = ModelBox.Text,
                    PcbRevision = BoardRevisionBox.Text,
                    Soc = SocBox.Text,
                    Ram = RamBox.Text,
                    Emmc = EmmcBox.Text,
                    Symptom = symptom,
                    Assessment = _lastBoardDetails
                },
                FirmwareMetadataCheck = _lastFirmwareCheck,
                UsbEnumeration = new
                {
                    Count = _devices.Count,
                    Devices = _devices.Select(d => new
                    {
                        d.Name, d.Manufacturer, d.DeviceId, d.HardwareIds,
                        d.VendorId, d.ProductId, d.PnpClass, d.Status, d.Service,
                        d.DriverProvider, d.DriverVersion, d.DriverInf,
                        d.ProblemCode, d.ProblemText, d.DriverStatus, d.InterfaceHint
                    }).ToArray()
                },
                AdbCheck = _lastAdbOutput,
                FastbootCheck = _lastFastbootOutput,
                DiagnosticOutput = OutputBox.Text
            };

            var extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
            if (extension == ".txt")
            {
                var text = new StringBuilder();
                text.AppendLine("STB FLASH TOOL — DIAGNOSTIC REPORT");
                text.AppendLine($"Generated: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
                text.AppendLine("Mode: Diagnostic only; no firmware or partition writes performed.");
                text.AppendLine();
                text.AppendLine("BOARD");
                text.AppendLine($"Model: {ModelBox.Text}");
                text.AppendLine($"PCB revision: {BoardRevisionBox.Text}");
                text.AppendLine($"SoC: {SocBox.Text}");
                text.AppendLine($"RAM: {RamBox.Text}");
                text.AppendLine($"eMMC: {EmmcBox.Text}");
                text.AppendLine($"Symptom: {symptom}");
                text.AppendLine($"Assessment: {_lastBoardDetails}");
                text.AppendLine();
                text.AppendLine("FIRMWARE METADATA CHECK");
                text.AppendLine(_lastFirmwareCheck);
                text.AppendLine();
                text.AppendLine($"USB PnP devices: {_devices.Count}");
                foreach (var device in _devices)
                {
                    text.AppendLine($"- {device.Name} | VID:PID {device.VendorId}:{device.ProductId}");
                    text.AppendLine($"  Manufacturer: {device.Manufacturer}; Class: {device.PnpClass}; Status: {device.Status}");
                    text.AppendLine($"  Hardware IDs: {device.HardwareIds}");
                    text.AppendLine($"  Driver: {device.DriverStatus}; Provider: {device.DriverProvider}; Version: {device.DriverVersion}; INF: {device.DriverInf}");
                    text.AppendLine($"  PnP: {device.ProblemText}; Interface: {device.InterfaceHint}");
                    text.AppendLine($"  Instance ID: {device.DeviceId}");
                }
                text.AppendLine();
                text.AppendLine("ADB CHECK");
                text.AppendLine(_lastAdbOutput);
                text.AppendLine();
                text.AppendLine("FASTBOOT CHECK");
                text.AppendLine(_lastFastbootOutput);
                text.AppendLine();
                text.AppendLine("DIAGNOSTIC OUTPUT");
                text.AppendLine(OutputBox.Text);
                await File.WriteAllTextAsync(dialog.FileName, text.ToString(), new UTF8Encoding(false));
            }
            else
            {
                var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(dialog.FileName, json, new UTF8Encoding(false));
            }

            Append("REPORT", $"Diagnostic report exported: {dialog.FileName}");
            await _logger.WriteAsync("REPORT", "Diagnostic report exported.");
            MessageBox.Show(this, "Laporan diagnostik berhasil disimpan.", "Export complete",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            Append("ERROR", $"Report export: {ex.Message}");
            MessageBox.Show(this, ex.Message, "Report export error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task RunSafeAsync(string category, Func<Task> action)
    {
        SetButtonsEnabled(false);
        try { await action(); }
        catch (Exception ex)
        {
            if (category == "DRIVER INSTALL")
            {
                DriverInstallStatusText.Text = $"INSTALL FAILED: {ex.Message}";
                DriverInstallStatusText.Foreground = System.Windows.Media.Brushes.OrangeRed;
            }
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
        BrowseDriverButton.IsEnabled = enabled;
        InstallDriverButton.IsEnabled = enabled;
        AssessBoardButton.IsEnabled = enabled;
        CheckFirmwareButton.IsEnabled = enabled;
        ExportReportButton.IsEnabled = enabled;
    }

    private void Append(string category, string message)
    {
        OutputBox.AppendText($"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] [{category}] {message}{Environment.NewLine}");
        OutputBox.ScrollToEnd();
    }
}