namespace MiniFab.Api.Models;

// Raised when a measurement breaks an SPC rule
public class SpcAlarm
{
    public int Id { get; set; }
    public int LotId { get; set; }
    public int StepId { get; set; }
    public int MeasurementId { get; set; }
    public string Message { get; set; } = "";
    public bool Acknowledged { get; set; }     // true after the lot is released
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}