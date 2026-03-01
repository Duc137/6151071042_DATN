namespace ParkingSystem.Models
{
    public class PaymentLogModel
    {
        public int Id { get; set; }
        public string LogTime { get; set; } = "";
        public string Username { get; set; } = "";
        public int? CardId { get; set; }
        public int? VehicleId { get; set; }
        public string FeeType { get; set; } = "";
        public int Amount { get; set; }
        public string Note { get; set; } = "";
    }
}
