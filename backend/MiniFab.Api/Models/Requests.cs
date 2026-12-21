namespace MiniFab.Api.Models;

// The data the browser sends to the API
public record StartLotRequest(string Product);
public record TrackInRequest(int EquipmentId);
public record HoldRequest(string Reason);
public record ChangeStateRequest(E10State State);