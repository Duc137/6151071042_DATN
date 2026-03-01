using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using System.Data.SQLite;
using ParkingSystem.Models;

namespace ParkingSystem.Services
{
    public class UserRepository
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public async Task<IEnumerable<UserModel>> GetAllAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<UserModel>(
                @"SELECT u.*, r.RoleName
          FROM Users u
          LEFT JOIN UserRoles r ON u.RoleId = r.Id"
            );
        }


        public async Task<UserModel?> GetByUsernameAsync(string username)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<UserModel>("SELECT * FROM Users WHERE Username = @username", new { username });
        }

        public async Task<int> InsertAsync(UserModel user)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"INSERT INTO Users (Username, PasswordHash, DisplayName, RoleId, IsActive)
                           VALUES (@Username, @PasswordHash, @DisplayName, @RoleId, @IsActive)";
            return await conn.ExecuteAsync(sql, user);
        }
        public async Task<UserModel?> AuthenticateAsync(string username, string password)
        {
            using var conn = new SQLiteConnection(_connStr);
            string passwordHash = ParkingSystem.Helpers.HashHelper.Hash(password);
            return await conn.QueryFirstOrDefaultAsync<UserModel>(
                "SELECT * FROM Users WHERE Username = @username AND PasswordHash = @passwordHash AND IsActive = 1",
                new { username, passwordHash });
        }

        public async Task<int> UpdateAsync(UserModel user)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"UPDATE Users SET DisplayName=@DisplayName, RoleId=@RoleId, IsActive=@IsActive, PasswordHash=@PasswordHash WHERE Id=@Id";
            return await conn.ExecuteAsync(sql, user);
        }
        public async Task<int> DeleteAsync(int id)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync("DELETE FROM Users WHERE Id=@id", new { id });
        }

    }
}
