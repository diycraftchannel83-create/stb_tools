using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace STBFlashTool.App.Services;

public sealed record FirmwareArchiveEntry(
    string Name,
    long CompressedBytes,
    long UncompressedBytes,
    string SafetyNote);

public sealed record FirmwareFileInspectionResult(
    string FileName,
    string FullPath,
    long FileSizeBytes,
    string DetectedType,
    string Sha256,
    string TrustedChecksum,
    string ChecksumStatus,
    IReadOnlyList<FirmwareArchiveEntry> Entries,
    string Details);

public sealed class FirmwareFileInspector
{
    private const long MaximumFileSizeBytes = 4L * 1024 * 1024 * 1024;
    private const int MaximumListedEntries = 300;
    private const long MaximumDeclaredExpandedBytes = 4L * 1024 * 1024 * 1024;

    public async Task<FirmwareFileInspectionResult> InspectAsync(
        string filePath,
        string? trustedSha256,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Pilih file firmware terlebih dahulu.", nameof(filePath));

        var info = new FileInfo(filePath);
        if (!info.Exists)
            throw new FileNotFoundException("File firmware tidak ditemukan.", filePath);
        if (info.Length <= 0)
            throw new InvalidDataException("File kosong tidak dapat diperiksa.");
        if (info.Length > MaximumFileSizeBytes)
            throw new InvalidDataException("Ukuran file melebihi batas pemeriksaan 4 GiB.");

        var normalizedTrusted = (trustedSha256 ?? string.Empty).Trim();
        if (normalizedTrusted.Length > 0 &&
            (normalizedTrusted.Length != 64 || !normalizedTrusted.All(Uri.IsHexDigit)))
            throw new FormatException("Trusted SHA-256 harus berisi tepat 64 karakter heksadesimal.");

        byte[] header = new byte[16];
        await using (var headerStream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            _ = await headerStream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        }

        string detectedType = DetectType(info.Extension, header);
        string sha256;
        await using (var hashStream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            1024 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            var hash = await SHA256.HashDataAsync(hashStream, cancellationToken);
            sha256 = Convert.ToHexString(hash);
        }

        string checksumStatus = normalizedTrusted.Length == 0
            ? "NOT PROVIDED — hash dihitung, belum diverifikasi terhadap sumber tepercaya"
            : CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(sha256), Convert.FromHexString(normalizedTrusted))
                ? "MATCH — SHA-256 sama dengan checksum yang diberikan"
                : "MISMATCH — JANGAN GUNAKAN file ini";

        var entries = new List<FirmwareArchiveEntry>();
        var archiveNotes = new List<string>();

        if (detectedType == "ZIP archive")
        {
            try
            {
                await using var archiveStream = new FileStream(
                    filePath, FileMode.Open, FileAccess.Read, FileShare.Read,
                    65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
                using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read, leaveOpen: false);

                long declaredExpandedBytes = 0;
                foreach (var entry in archive.Entries.Take(MaximumListedEntries))
                {
                    declaredExpandedBytes = Math.Min(
                        long.MaxValue, declaredExpandedBytes + Math.Max(0, entry.Length));

                    var unsafePath = IsUnsafeArchivePath(entry.FullName);
                    var highRatio = entry.CompressedLength == 0
                        ? entry.Length > 0
                        : entry.Length / (double)entry.CompressedLength > 100.0;
                    var oversized = entry.Length > 1024L * 1024 * 1024;
                    var note = unsafePath ? "SUSPICIOUS PATH — no extraction performed"
                        : highRatio ? "HIGH COMPRESSION RATIO — inspect cautiously"
                        : oversized ? "LARGE ENTRY — no extraction performed"
                        : "Metadata only";

                    entries.Add(new FirmwareArchiveEntry(
                        entry.FullName, entry.CompressedLength, entry.Length, note));
                }

                if (archive.Entries.Count > MaximumListedEntries)
                    archiveNotes.Add($"Listing dibatasi ke {MaximumListedEntries} dari {archive.Entries.Count} entry.");
                if (declaredExpandedBytes > MaximumDeclaredExpandedBytes)
                    archiveNotes.Add("Total ukuran expanded yang dinyatakan melewati batas 4 GiB.");
                if (entries.Any(e => e.SafetyNote.StartsWith("SUSPICIOUS", StringComparison.Ordinal)))
                    archiveNotes.Add("Ada nama/path entry yang berpotensi traversal atau path absolut.");
                if (entries.Any(e => e.SafetyNote.StartsWith("HIGH", StringComparison.Ordinal)))
                    archiveNotes.Add("Ada entry dengan rasio kompresi di atas 100:1.");
            }
            catch (InvalidDataException ex)
            {
                archiveNotes.Add($"Header ZIP tidak dapat dibaca sebagai arsip valid: {ex.Message}");
            }
        }

        var detail = new StringBuilder();
        detail.AppendLine("FIRMWARE FILE INSPECTION — READ ONLY");
        detail.AppendLine($"File: {info.Name}");
        detail.AppendLine($"Size: {info.Length:N0} bytes");
        detail.AppendLine($"Detected type: {detectedType}");
        detail.AppendLine($"SHA-256: {sha256}");
        detail.AppendLine($"Trusted checksum: {(normalizedTrusted.Length == 0 ? "Not supplied" : normalizedTrusted.ToUpperInvariant())}");
        detail.AppendLine($"Checksum status: {checksumStatus}");
        detail.AppendLine("No extraction, script execution, download, device write, or flashing was performed.");

        if (archiveNotes.Count > 0)
        {
            detail.AppendLine("Archive notes:");
            foreach (var note in archiveNotes) detail.AppendLine($"- {note}");
        }

        if (entries.Count > 0)
        {
            detail.AppendLine($"Archive entries listed: {entries.Count}");
            foreach (var entry in entries)
                detail.AppendLine($"- {entry.Name} | compressed={entry.CompressedBytes:N0} | expanded={entry.UncompressedBytes:N0} | {entry.SafetyNote}");
        }

        detail.AppendLine("This inspection does not validate firmware authenticity, vendor signature, partition compatibility, bootloader generation, or recovery safety.");

        return new FirmwareFileInspectionResult(
            info.Name, info.FullName, info.Length, detectedType, sha256,
            normalizedTrusted.ToUpperInvariant(), checksumStatus, entries, detail.ToString());
    }

    private static string DetectType(string extension, byte[] header)
    {
        if (header.Length >= 4 &&
            header[0] == 0x50 && header[1] == 0x4B &&
            (header[2] == 0x03 || header[2] == 0x05 || header[2] == 0x07))
            return "ZIP archive";
        if (header.Length >= 6 && header.AsSpan(0, 6).SequenceEqual(new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C }))
            return "7-Zip archive";
        if (header.Length >= 4 && header.AsSpan(0, 4).SequenceEqual(new byte[] { 0x52, 0x61, 0x72, 0x21 }))
            return "RAR archive";
        if (header.Length >= 2 && header[0] == 0x1F && header[1] == 0x8B)
            return "GZip stream";
        if (header.Length >= 6 && Encoding.ASCII.GetString(header, 0, 6) == "ANDROID")
            return "Android boot image candidate";
        if (header.Length >= 4 && Encoding.ASCII.GetString(header, 0, 4) == "UBI#")
            return "UBI image candidate";
        if (header.Length >= 4 && Encoding.ASCII.GetString(header, 0, 4) == "hsqs")
            return "SquashFS image candidate";

        return extension.ToLowerInvariant() switch
        {
            ".img" => "IMG image (format not confirmed by header)",
            ".bin" => "BIN binary (format not confirmed by header)",
            ".zip" => "ZIP extension (header not recognized)",
            ".7z" => "7-Zip extension (header not recognized)",
            ".rar" => "RAR extension (header not recognized)",
            _ => "Unknown / raw binary"
        };
    }

    private static bool IsUnsafeArchivePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;
        var normalized = path.Replace('\\', '/');
        return normalized.StartsWith("/", StringComparison.Ordinal) ||
               normalized.StartsWith("//", StringComparison.Ordinal) ||
               Path.IsPathRooted(path) ||
               normalized.Split('/').Any(part => part == "..");
    }
}
