using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using STBFlashTool.App.Services;
using Xunit;

namespace STBFlashTool.Tests;

public sealed class DiagnosticServiceTests
{
    [Fact]
    public void BoardAssessment_RejectsIncompleteIdentity()
    {
        var result = new BoardAssessmentService().Assess(
            "ZTE ZXV10 B860H", "", "", "", "", "Bootloop");

        Assert.False(result.IsIdentityComplete);
        Assert.Contains("DO NOT FLASH", result.Status);
    }

    [Fact]
    public void BoardAssessment_CompleteIdentityStillDoesNotApproveCompatibility()
    {
        var result = new BoardAssessmentService().Assess(
            "ZTE ZXV10 B860H", "REV-A", "UnknownSoC-123", "DDR3 2GB", "eMMC 8GB", "Bootloop");

        Assert.True(result.IsIdentityComplete);
        Assert.Contains("COMPATIBILITY NOT VERIFIED", result.Status);
        Assert.Contains("has NOT been established", result.Details);
    }

    [Fact]
    public void FirmwareMetadataChecker_RejectsMismatch()
    {
        var result = new FirmwareCompatibilityChecker().Compare(
            "Model-A", "REV-A", "SoC-A", "DDR3 2GB", "eMMC 8GB",
            "Model-A", "REV-B", "SoC-A", "DDR3 2GB", "eMMC 8GB");

        Assert.False(result.IsExactMetadataMatch);
        Assert.Contains("MISMATCH", result.Status);
    }

    [Fact]
    public void FirmwareMetadataChecker_DoesNotCallMatchFlashApproval()
    {
        var result = new FirmwareCompatibilityChecker().Compare(
            "Model-A", "REV-A", "SoC-A", "DDR3 2GB", "eMMC 8GB",
            "Model-A", "REV-A", "SoC-A", "DDR3 2GB", "eMMC 8GB");

        Assert.True(result.IsExactMetadataMatch);
        Assert.Contains("NOT APPROVED FOR FLASHING", result.Status);
    }

    [Fact]
    public async Task FirmwareInspector_CalculatesSha256AndChecksTrustedHash()
    {
        var path = Path.Combine(Path.GetTempPath(), $"stb-test-{Guid.NewGuid():N}.bin");
        try
        {
            await File.WriteAllTextAsync(path, "abc", Encoding.UTF8);
            var expected = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path)));

            var result = await new FirmwareFileInspector().InspectAsync(path, expected);

            Assert.Equal(expected, result.Sha256);
            Assert.StartsWith("MATCH", result.ChecksumStatus);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task FirmwareInspector_WarnsAboutZipPathTraversalWithoutExtraction()
    {
        var path = Path.Combine(Path.GetTempPath(), $"stb-test-{Guid.NewGuid():N}.zip");
        try
        {
            using (var stream = new FileStream(path, FileMode.CreateNew))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("../outside.txt");
                await using var writer = new StreamWriter(entry.Open());
                await writer.WriteAsync("not extracted");
            }

            var result = await new FirmwareFileInspector().InspectAsync(path, null);

            Assert.Equal("ZIP archive", result.DetectedType);
            Assert.Contains(result.Entries, x => x.SafetyNote.StartsWith("SUSPICIOUS", StringComparison.Ordinal));
            Assert.Contains("no extraction", result.Details, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
