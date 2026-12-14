using System.Diagnostics;

namespace STBFlashTool.App.Services;

/// <summary>
/// Read-only Windows Driver Store inspection. Driver installation is intentionally not exposed.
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

        try
        {
            var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
            var stderrTask = process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);
            var output = (await stdoutTask) + Environment.NewLine + (await stderrTask);
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"PnPUtil failed ({process.ExitCode}): {output}");
            return output;
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
            throw;
        }
    }
}
