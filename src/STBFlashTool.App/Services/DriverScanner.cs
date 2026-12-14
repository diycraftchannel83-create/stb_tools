using System.Management;
using STBFlashTool.App.Models;

namespace STBFlashTool.App.Services;

public sealed class DriverScanner
{
    public Task<IReadOnlyList<UsbDeviceInfo>> ScanProblemDevicesAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<UsbDeviceInfo>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = new List<UsbDeviceInfo>();
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_PnPEntity WHERE PNPDeviceID LIKE '%USB%' AND ConfigManagerErrorCode <> 0");
            using var collection = searcher.Get();

            foreach (ManagementObject device in collection)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var id = device["PNPDeviceID"]?.ToString() ?? "";
                int code;
                try { code = Convert.ToInt32(device["ConfigManagerErrorCode"] ?? -1); }
                catch { code = -1; }

                result.Add(new UsbDeviceInfo
                {
                    DeviceId = id,
                    Name = device["Name"]?.ToString() ?? "(unknown device)",
                    Manufacturer = device["Manufacturer"]?.ToString() ?? "",
                    Status = device["Status"]?.ToString() ?? "",
                    PnpClass = device["PNPClass"]?.ToString() ?? "",
                    Service = device["Service"]?.ToString() ?? "",
                    ProblemCode = code
                });
            }
            return result;
        }, cancellationToken);
    }
}