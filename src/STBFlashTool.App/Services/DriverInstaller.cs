using System.Diagnostics;
using System.IO;
using System.Security;

namespace STBFlashTool.App.Services;

/// <summary>
/// Installs a locally supplied Windows INF package through PnPUtil.
/// Windows remains responsible for enforcing catalog trust and driver-signing policy.
/// </summary>
public sealed class DriverInstaller
{
    public async Task<string> InstallAsync(string infPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(infPath) || !File.Exists(infPath))
            throw new FileNotFoundException("Driver INF file was not found.", infPath);

        if (!string.Equals(Path.GetExtension(infPath), ".inf", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Only Windows .inf driver packages are accepted.");

        var directory = Path.GetDirectoryName(Path.GetFullPath(infPath))
            ?? throw new InvalidOperationException("Unable to resolve driver package directory.");
        var catalog = FindCatalog(infPath, directory);
        if (catalog is null)
            throw new InvalidOperationException(
                "No matching CatalogFile (.cat) was found beside the INF. Select the complete official signed driver package.");

        var signature = await VerifyCatalogSignatureAsync(catalog, cancellationToken);
        if (!signature.Valid)
            throw new SecurityException($"Driver catalog signature is not valid: {signature.Status}. Installation was blocked.");

        var start = new ProcessStartInfo
        {
            FileName = "pnputil.exe",
            Arguments = $"/add-driver {Quote(Path.GetFullPath(infPath))} /install",
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        };

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Windows could not start PnPUtil.");
        await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                $"PnPUtil returned exit code {process.ExitCode}. Check Device Manager and Windows driver installation logs.");

        return $"Driver package staged/installed successfully. INF: {Path.GetFileName(infPath)}; CAT: {Path.GetFileName(catalog)}. " +
               "Rescan Device Manager/USB and verify the exact device Hardware ID before servicing.";
    }

    private static string? FindCatalog(string infPath, string directory)
    {
        var lines = File.ReadAllLines(infPath);
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith(";", StringComparison.Ordinal)) continue;
            var equals = trimmed.IndexOf('=');
            if (equals < 0) continue;
            var key = trimmed[..equals].Trim();
            if (!key.StartsWith("CatalogFile", StringComparison.OrdinalIgnoreCase)) continue;
            var value = trimmed[(equals + 1)..].Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(value)) continue;
            var candidate = Path.GetFullPath(Path.Combine(directory, value));
            if (candidate.StartsWith(Path.GetFullPath(directory) + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase) && File.Exists(candidate))
                return candidate;
        }

        var fallback = Directory.GetFiles(directory, "*.cat", SearchOption.TopDirectoryOnly);
        return fallback.Length == 1 ? fallback[0] : null;
    }

    private static async Task<(bool Valid, string Status)> VerifyCatalogSignatureAsync(
        string catalogPath, CancellationToken cancellationToken)
    {
        var escaped = catalogPath.Replace("'", "''");
        var script = $"$s=Get-AuthenticodeSignature -LiteralPath '{escaped}'; " +
                     "if ($s.Status -eq 'Valid') { 'VALID' } else { 'INVALID:' + $s.Status + ':' + $s.StatusMessage }";
        var start = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = "-NoProfile -NonInteractive -ExecutionPolicy AllSigned -Command " + Quote(script),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Unable to start Windows signature validation.");
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var output = (await stdout).Trim();
        var error = (await stderr).Trim();
        if (process.ExitCode != 0)
            return (false, string.IsNullOrWhiteSpace(error) ? "PowerShell validation failed" : error);
        return output.Equals("VALID", StringComparison.OrdinalIgnoreCase)
            ? (true, "Valid")
            : (false, string.IsNullOrWhiteSpace(output) ? "Unknown signature state" : output);
    }

    private static string Quote(string value) => "\"" + value.Replace("\"", "\\\"") + "\"";
}
