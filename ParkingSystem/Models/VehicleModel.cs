namespace ParkingSystem.Models
{
    public class VehicleModel
    {
        public int Id { get; set; }
        public string LicensePlate { get; set; } = "";
        public string OwnerName { get; set; } = "";
        public string Address { get; set; } = "";
        public string Phone { get; set; } = "";
        public string IdentityNumber { get; set; } = "";
        public int VehicleTypeId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? EmbeddingPath { get; set; }    
        public string? RegisterPath { get; set; }    

    }
}
