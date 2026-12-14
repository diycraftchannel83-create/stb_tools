namespace STBFlashTool.App.Models;

public sealed record DetectionLogEntry(
    DateTimeOffset Timestamp,
    string Category,
    string Message,
    string? TicketId = null);