namespace MiniFab.Api.Models;

// Records how long each tool stays in each E10 state (used later for OEE and uptime)
public class EquipmentStateLog
{
    public int Id { get; set; }
    public int EquipmentId { get; set; }
    public E10State State { get; set; }
    public DateTime Start { get; set; }
    public DateTime? End { get; set; }          // null = still in this state
}