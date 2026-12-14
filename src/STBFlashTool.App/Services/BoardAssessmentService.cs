namespace STBFlashTool.App.Services;

public sealed record BoardAssessmentResult(bool IsIdentityComplete, string Status, string Details);

public sealed class BoardAssessmentService
{
    public BoardAssessmentResult Assess(
        string model,
        string boardRevision,
        string soc,
        string ram,
        string emmc,
        string symptom)
    {
        var fields = new Dictionary<string, string>
        {
            ["Model"] = model.Trim(),
            ["PCB revision"] = boardRevision.Trim(),
            ["SoC / chipset"] = soc.Trim(),
            ["RAM type / size"] = ram.Trim(),
            ["eMMC marking / capacity"] = emmc.Trim()
        };

        var missing = fields.Where(x => string.IsNullOrWhiteSpace(x.Value))
            .Select(x => x.Key)
            .ToArray();

        var complete = missing.Length == 0;
        var status = complete
            ? "IDENTITY RECORDED — COMPATIBILITY NOT VERIFIED"
            : "INCOMPLETE IDENTITY — DO NOT FLASH";

        var lines = new List<string>
        {
            $"Board assessment: {status}",
            $"Observed symptom: {symptom}",
            $"Recorded at: {DateTimeOffset.Now:O}"
        };

        lines.AddRange(fields.Select(x =>
            $"{x.Key}: {(string.IsNullOrWhiteSpace(x.Value) ? "[NOT IDENTIFIED]" : x.Value)}"));

        if (!complete)
            lines.Add($"Missing required identification: {string.Join(", ", missing)}.");

        lines.Add("Safety gate: firmware compatibility has NOT been established.");
        lines.Add("No firmware was selected, downloaded, written, or flashed.");
        lines.Add("Next verification: compare exact PCB revision, SoC, RAM/eMMC profile, and trusted firmware provenance.");

        return new BoardAssessmentResult(complete, status, string.Join(Environment.NewLine, lines));
    }
}