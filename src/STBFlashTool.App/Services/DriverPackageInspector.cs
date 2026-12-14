using System.Diagnostics;

namespace STBFlashTool.App.Services;

/// <summary>
/// Read-only Windows Driver Store inspection. Installation is intentionally not exposed
/// until package signature, catalog, architecture and target Hardware ID validation are implemented.
/// </summary>
public sealed class DriverPackageInspector
{
    public async Task<string> ListThirdPartyDriversAsync(CancellationToken ct = default)
    {
        var start = new ProcessStartInfo
        {
            FileName = "pnputil.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add("/enum-drivers");

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Unable to start pnputil.exe.");

        var stdout = process.StandardOutput.ReadToEndAsync(ct);
        var stderr = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        var output = (await stdout) + Environment.NewLine + (await stderr);
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"PnPUtil failed ({process.ExitCode}): {output}");
        return output;
    }
}