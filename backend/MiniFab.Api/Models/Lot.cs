namespace MiniFab.Api.Models;
    public class Lot
    {
       public int Id { get; set; }
        public string LotNumber { get; set; } = "";     // e.g. "LOT-01"
        public string Product { get; set; } = ""; 
        public int WaferCount { get; set; } = 25;

        public int CurrentStepId { get; set; }
        public Step CurrentStep { get; set; } = null!;
       
       public int? EquipmentId { get; set; }
        public Equipment? Equipment { get; set; }

        public LotState State { get; set; } = LotState.Queued;
        public string? HoldReason { get; set; } = "";     // e.g. "Customer requested hold"
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime StateSince { get; set; } = DateTime.UtcNow;

        public List<LotHistory> History { get; set; } = new();
    }
