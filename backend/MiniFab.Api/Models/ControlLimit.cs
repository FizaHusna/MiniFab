namespace MiniFab.Api.Models;

// The "normal range" for one measured step, calculated from its first 25 measurements
public class ControlLimit
{
    public int Id { get; set; }
    public int StepId { get; set; }
    public double Mean { get; set; }       // centre line
    public double Sigma { get; set; }      // standard deviation
    public double Ucl { get; set; }        // upper control limit = mean + 3σ
    public double Lcl { get; set; }        // lower control limit = mean - 3σ
    public int SampleSize { get; set; }
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
}