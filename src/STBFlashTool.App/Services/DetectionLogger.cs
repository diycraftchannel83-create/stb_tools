using System.IO;
using System.Text.Json;
using STBFlashTool.App.Models;

namespace STBFlashTool.App.Services;

public sealed class DetectionLogger
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public DetectionLogger(string logDirectory)
    {
        Directory.CreateDirectory(logDirectory);
        _filePath = Path.Combine(logDirectory, "usb-detection.jsonl");
    }

    public async Task WriteAsync(string category, string message, string? ticketId = null,
        CancellationToken cancellationToken = default)
    {
        var entry = new DetectionLogEntry(DateTimeOffset.Now, category, message, ticketId);
        var line = JsonSerializer.Serialize(entry, JsonOptions);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(_filePath, line + Environment.NewLine, cancellationToken);
        }
        finally { _gate.Release(); }
    }
}