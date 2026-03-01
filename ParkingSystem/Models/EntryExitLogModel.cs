public class EntryExitLogModel
{
    public int Id { get; set; }
    public int CardId { get; set; }
    public int? VehicleId { get; set; }
    public string? EntryTime { get; set; }
    public string? ExitTime { get; set; }
    public int FeeCharged { get; set; }
    public int? HandledByUserId { get; set; }
    public string? CameraSnapshotPath { get; set; }
    public bool IsOvernight { get; set; }
    public string? EntryPlate { get; set; }    // Thêm dòng này
    public string? ExitPlate { get; set; }     // Thêm dòng này
}
