namespace STBFlashTool.App.Models;

public sealed class UsbDeviceInfo
{
    public string DeviceId { get; init; } = "";
    public string Name { get; init; } = "";
    public string Manufacturer { get; init; } = "";
    public string Status { get; init; } = "";
    public string PnpClass { get; init; } = "";
    public string Service { get; init; } = "";
    public string VendorId { get; init; } = "";
    public string ProductId { get; init; } = "";
    public int ProblemCode { get; init; }
    public string ProblemText => ProblemCode switch
    {
        0 => "OK",
        10 => "Cannot start (Code 10)",
        18 => "Reinstall driver (Code 18)",
        22 => "Disabled (Code 22)",
        28 => "Driver missing (Code 28)",
        31 => "Driver load failed (Code 31)",
        43 => "Device reported error (Code 43)",
        _ => ProblemCode == 0 ? "OK" : $"Problem code {ProblemCode}"
    };
}