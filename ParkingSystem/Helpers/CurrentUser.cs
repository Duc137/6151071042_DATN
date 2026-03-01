namespace ParkingSystem.Helpers
{
    public static class CurrentUser
    {
        public static string Username { get; set; } = "admin"; // default nếu chưa đăng nhập
        public static int UserId { get; set; } = 1; // default, sửa lại khi login
    }
}
