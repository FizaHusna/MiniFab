namespace MiniFab.Api.Models;

    public class Step
    {
       public int Id { get; set; }
        public int Sequence { get; set; }
        public string Name { get; set; } = "";
        public string? Parameter { get; set; }     // e.g. "Thickness (nm)", null if not measured
        public double? Target { get; set; }     // e.g. 100.0, null if not measured
    }