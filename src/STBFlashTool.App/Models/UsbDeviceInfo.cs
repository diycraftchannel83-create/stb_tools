namespace STBFlashTool.App.Models;

public sealed class UsbDeviceInfo
{
    public string DeviceId { get; init; } = "";
    public string HardwareIds { get; init; } = "";
    public string Name { get; init; } = "";
    public string Manufacturer { get; init; } = "";
    public string Status { get; init; } = "";
    public string PnpClass { get; init; } = "";
    public string Service { get; init; } = "";
    public string DriverProvider { get; init; } = "";
    public string DriverVersion { get; init; } = "";
    public string DriverInf { get; init; } = "";
    public string VendorId { get; init; } = "";
    public string ProductId { get; init; } = "";
    public int ProblemCode { get; init; }

    public string DriverStatus => ProblemCode switch
    {
        0 when !string.IsNullOrWhiteSpace(DriverInf) => "Driver OK",
        0 => "No problem reported",
        22 => "Disabled",
        28 => "Driver missing",
        10 or 31 => "Driver start/load error",
        43 => "Device error",
        _ => $"PnP code {ProblemCode}"
    };

    public string InterfaceHint
    {
        get
        {
            var value = (Name + " " + DeviceId + " " + HardwareIds).ToUpperInvariant();
            if (value.Contains("ADB") || value.Contains("ANDROID")) return "Possible Android / ADB";
            if (value.Contains("FASTBOOT") || value.Contains("BOOTLOADER")) return "Possible Bootloader";
            if (value.Contains("USB COMPOSITE")) return "USB Composite";
            return "USB PnP only — protocol unverified";
        }
    }

    public string ProblemText => ProblemCode switch
    {
        0 => "OK",
        10 => "Cannot start (Code 10)",
        18 => "Reinstall driver (Code 18)",
        22 => "Disabled (Code 22)",
        28 => "Driver missing (Code 28)",
        31 => "Driver load failed (Code 31)",
        43 => "Device reported error (Code 43)",
        _ => $"Problem code {ProblemCode}"
    };
}