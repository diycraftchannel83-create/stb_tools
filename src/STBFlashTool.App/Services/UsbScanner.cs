using System.Management;
using System.Text.RegularExpressions;
using STBFlashTool.App.Models;

namespace STBFlashTool.App.Services;

public sealed class UsbScanner
{
    private static readonly Regex VidRegex =
        new(@"VID_([0-9A-F]{4})", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex PidRegex =
        new(@"PID_([0-9A-F]{4})", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public Task<IReadOnlyList<UsbDeviceInfo>> ScanAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<UsbDeviceInfo>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var signedDrivers = ReadSignedDrivers();
            var items = new List<UsbDeviceInfo>();

            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_PnPEntity WHERE PNPDeviceID LIKE '%USB%'");
            using var collection = searcher.Get();

            foreach (ManagementObject device in collection)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var id = device["PNPDeviceID"]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(id)) continue;

                int code;
                try { code = Convert.ToInt32(device["ConfigManagerErrorCode"] ?? 0); }
                catch { code = -1; }

                var hardwareIds = device["HardwareID"] is string[] ids
                    ? string.Join(" | ", ids)
                    : device["HardwareID"]?.ToString() ?? "";
                signedDrivers.TryGetValue(id, out var driver);

                items.Add(new UsbDeviceInfo
                {
                    DeviceId = id,
                    HardwareIds = hardwareIds,
                    Name = device["Name"]?.ToString() ?? "(unnamed USB device)",
                    Manufacturer = device["Manufacturer"]?.ToString() ?? "",
                    Status = device["Status"]?.ToString() ?? "",
                    PnpClass = device["PNPClass"]?.ToString() ?? "",
                    Service = device["Service"]?.ToString() ?? "",
                    VendorId = Match(VidRegex, id),
                    ProductId = Match(PidRegex, id),
                    ProblemCode = code,
                    DriverProvider = driver.Provider,
                    DriverVersion = driver.Version,
                    DriverInf = driver.Inf
                });
            }

            return items
                .GroupBy(x => x.DeviceId, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(x => x.Name)
                .ToList();
        }, cancellationToken);
    }

    private static Dictionary<string, (string Provider, string Version, string Inf)> ReadSignedDrivers()
    {
        var result = new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, DriverProviderName, DriverVersion, InfName FROM Win32_PnPSignedDriver");
            using var collection = searcher.Get();
            foreach (ManagementObject item in collection)
            {
                var id = item["DeviceID"]?.ToString();
                if (string.IsNullOrWhiteSpace(id)) continue;
                result[id] = (
                    item["DriverProviderName"]?.ToString() ?? "",
                    item["DriverVersion"]?.ToString() ?? "",
                    item["InfName"]?.ToString() ?? "");
            }
        }
        catch
        {
            // Driver metadata is supplementary; USB enumeration remains usable.
        }
        return result;
    }

    private static string Match(Regex regex, string value)
    {
        var match = regex.Match(value);
        return match.Success ? match.Groups[1].Value.ToUpperInvariant() : "";
    }
}