namespace ParkingSystem.Models
{
    public class UserModel
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public int RoleId { get; set; }
        public bool IsActive { get; set; }
        public string RoleName { get; set; } = "";
    }
}
