namespace STBFlashTool.App.Models;

public sealed class ServiceJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TicketNumber { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public string DeviceModel { get; set; } = "ZTE ZXV10 B860H";
    public string SerialNumber { get; set; } = "";
    public string ReportedSymptom { get; set; } = "";
    public string TechnicianDiagnosis { get; set; } = "";
    public string RepairAction { get; set; } = "";
    public string Status { get; set; } = "Received";
    public string Notes { get; set; } = "";
}