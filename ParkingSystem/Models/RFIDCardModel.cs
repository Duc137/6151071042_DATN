public class RFIDCardModel
{
    public int Id { get; set; }
    public string CardCode { get; set; } = "";
    public string CardType { get; set; } = "Daily";
    public bool IsAssigned { get; set; }
    public int? AssignedToVehicleId { get; set; }
    public string? AssignedLicensePlate { get; set; }
    public string? StartDate { get; set; }
    public string? ExpiryDate { get; set; }
    public bool IsActive { get; set; }

    public bool IsExpired
    {
        get
        {
            if (CardType == "Monthly" && !string.IsNullOrWhiteSpace(ExpiryDate) &&
                DateTime.TryParse(ExpiryDate, out var expiry))
                return expiry < DateTime.Today;
            return false;
        }
    }


}
