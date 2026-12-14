namespace STBFlashTool.App.Services;

public sealed record FirmwareCompatibilityResult(
    bool IsExactMetadataMatch,
    string Status,
    string Details);

public sealed class FirmwareCompatibilityChecker
{
    public FirmwareCompatibilityResult Compare(
        string boardModel,
        string boardRevision,
        string boardSoc,
        string boardRam,
        string boardEmmc,
        string firmwareModel,
        string firmwareRevision,
        string firmwareSoc,
        string firmwareRam,
        string firmwareEmmc)
    {
        var pairs = new (string Label, string Board, string Firmware)[]
        {
            ("Model", boardModel, firmwareModel),
            ("PCB revision", boardRevision, firmwareRevision),
            ("SoC / chipset", boardSoc, firmwareSoc),
            ("RAM type / size", boardRam, firmwareRam),
            ("eMMC profile", boardEmmc, firmwareEmmc)
        };

        var missing = pairs
            .Where(x => string.IsNullOrWhiteSpace(x.Board) || string.IsNullOrWhiteSpace(x.Firmware))
            .Select(x => x.Label)
            .ToArray();

        var mismatches = pairs
            .Where(x => !string.IsNullOrWhiteSpace(x.Board)
                     && !string.IsNullOrWhiteSpace(x.Firmware)
                     && !string.Equals(x.Board.Trim(), x.Firmware.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(x => $"{x.Label}: board='{x.Board.Trim()}', firmware='{x.Firmware.Trim()}'")
            .ToArray();

        var exactMatch = missing.Length == 0 && mismatches.Length == 0;
        var status = exactMatch
            ? "METADATA MATCH — NOT APPROVED FOR FLASHING"
            : mismatches.Length > 0
                ? "MISMATCH — DO NOT USE THIS FIRMWARE"
                : "INCOMPLETE METADATA — DO NOT USE";

        var lines = new List<string>
        {
            $"Firmware metadata result: {status}",
            $"Compared at: {DateTimeOffset.Now:O}"
        };

        if (missing.Length > 0)
            lines.Add($"Missing values: {string.Join(", ", missing)}.");
        if (mismatches.Length > 0)
            lines.AddRange(mismatches.Select(x => $"Mismatch: {x}"));

        lines.Add(exactMatch
            ? "All five metadata fields match by exact trimmed text (case-insensitive)."
            : "The metadata did not pass the exact-match screen.");

        lines.Add("This check does NOT verify firmware authenticity, cryptographic hash/signature, binary contents, partition layout, bootloader generation, or recovery safety.");
        lines.Add("A metadata match is not authorization to flash. No firmware was opened, selected, downloaded, written, or flashed.");

        return new FirmwareCompatibilityResult(exactMatch, status, string.Join(Environment.NewLine, lines));
    }
}