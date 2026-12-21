namespace MiniFab.Api.Models;

public class LotHistory
{
    public int Id { get; set; }
    public int LotId { get; set; }
    public string Action { get; set; } = "";        // TrackIn, TrackOut, Hold, Release
    public string StepName { get; set; } = "";
    public string? EquipmentName { get; set; }
    public string? Comment { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
