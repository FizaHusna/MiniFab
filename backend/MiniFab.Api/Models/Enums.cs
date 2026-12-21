namespace MiniFab.Api.Models; 
    public enum LotState { Queued, Processing, OnHold, Completed }

    public enum E10State
    {
        Productive,
        Standby,
        Engineering,
        ScheduledDown,
        UnscheduledDown,
        NonScheduledDown,
    }
