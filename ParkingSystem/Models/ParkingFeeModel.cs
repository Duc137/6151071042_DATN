namespace ParkingSystem.Models
{
    public class ParkingFeeModel
    {
        public int Id { get; set; }
        public int VehicleTypeId { get; set; }
        public int DailyFee { get; set; }
        public int OvernightFee { get; set; }
        public int MonthlyCardFee { get; set; }
        public int MonthlyCardRenewalFee { get; set; }
        public int LostCardFee { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? TypeName { get; set; }
    }
}
