namespace ParkingSystem.Models
{
    public class ShiftLogModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public DateTime ShiftStart { get; set; }
        public DateTime? ShiftEnd { get; set; }
        public int TotalAmount { get; set; }
        public string Notes { get; set; } = "";
    }
}
