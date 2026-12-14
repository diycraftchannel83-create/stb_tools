using System.IO;
using System.Text.Json;
using STBFlashTool.App.Models;

namespace STBFlashTool.App.Services;

public sealed class ServiceJobRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    public ServiceJobRepository(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _filePath = Path.Combine(dataDirectory, "service-jobs.json");
    }

    public async Task<IReadOnlyList<ServiceJob>> LoadAsync()
    {
        if (!File.Exists(_filePath)) return Array.Empty<ServiceJob>();
        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<ServiceJob>>(stream, _options)
            ?? new List<ServiceJob>();
    }

    public async Task SaveAsync(IEnumerable<ServiceJob> jobs)
    {
        var temporaryPath = _filePath + ".tmp";
        await using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await JsonSerializer.SerializeAsync(stream, jobs, _options);
            await stream.FlushAsync();
        }
        File.Move(temporaryPath, _filePath, true);
    }
}