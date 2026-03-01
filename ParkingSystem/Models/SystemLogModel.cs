namespace ParkingSystem.Models
{
    public class SystemLogModel
    {
        public int Id { get; set; }
        public DateTime LogTime { get; set; }
        public string Username { get; set; } = "";
        public string Action { get; set; } = "";
        public string Details { get; set; } = "";
    }
}
