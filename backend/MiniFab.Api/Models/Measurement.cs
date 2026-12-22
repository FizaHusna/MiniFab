namespace MiniFab.Api.Models;
    public class Measurement
    {
        public int Id { get; set; }
        public int LotId { get; set; }
        public int StepId { get; set; }
        public double Value { get; set; }     // e.g. 98.5
        public bool OutOfControl { get; set; }     // true if the value breaks an SPC rule
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
 