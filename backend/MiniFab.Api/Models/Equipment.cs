namespace MiniFab.Api.Models;

public class Equipment
{
    public int Id { get; set; }
    public string Name { get; set; } = "";     // e.g. "ETCH-01"
    public int StepId { get; set; }
    public Step Step { get; set; } = null!;
    public E10State State { get; set; } = E10State.Standby;
    public DateTime StateSince { get; set; } = DateTime.UtcNow;
}