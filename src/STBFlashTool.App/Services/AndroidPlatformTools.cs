using System.IO;
namespace STBFlashTool.App.Services;

public sealed class AndroidPlatformTools(PlatformToolsRunner runner, string toolsDirectory)
{
    private string AdbPath => Path.Combine(toolsDirectory, "adb.exe");
    private string FastbootPath => Path.Combine(toolsDirectory, "fastboot.exe");

    public Task<string> GetAdbDevicesAsync(CancellationToken ct = default) =>
        runner.RunAsync(AdbPath, ["devices", "-l"], TimeSpan.FromSeconds(12), ct);

    public Task<string> GetFastbootDevicesAsync(CancellationToken ct = default) =>
        runner.RunAsync(FastbootPath, ["devices", "-l"], TimeSpan.FromSeconds(12), ct);

    public Task<string> GetAdbVersionAsync(CancellationToken ct = default) =>
        runner.RunAsync(AdbPath, ["version"], TimeSpan.FromSeconds(8), ct);
}