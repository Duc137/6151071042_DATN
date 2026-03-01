using System.Threading.Tasks;
using ParkingSystem.Models;
using Dapper;
using System.Data.SQLite;

namespace ParkingSystem.Services
{
    public class UserService
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        // Đăng nhập
        public async Task<UserModel?> LoginAsync(string username, string passwordHash)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = "SELECT * FROM Users WHERE Username = @username AND PasswordHash = @password AND IsActive = 1";
            return await conn.QueryFirstOrDefaultAsync<UserModel>(sql, new { username, password = passwordHash });
        }

        // Lấy user theo ID
        public async Task<UserModel?> GetByIdAsync(int userId)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<UserModel>(
                "SELECT * FROM Users WHERE Id = @userId", new { userId });
        }

        // Đổi mật khẩu
        public async Task<int> ChangePasswordAsync(int userId, string newHash)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = "UPDATE Users SET PasswordHash = @newHash WHERE Id = @userId";
            return await conn.ExecuteAsync(sql, new { userId, newHash });
        }

    }
}
