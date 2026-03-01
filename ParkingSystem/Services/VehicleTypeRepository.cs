using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using System.Data.SQLite;
using ParkingSystem.Models;

namespace ParkingSystem.Services
{
    public class VehicleTypeRepository
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public async Task<IEnumerable<VehicleTypeModel>> GetAllAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<VehicleTypeModel>("SELECT * FROM VehicleTypes");
        }
        public async Task<VehicleTypeModel?> GetByIdAsync(int id)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<VehicleTypeModel>("SELECT * FROM VehicleTypes WHERE Id = @id", new { id });
        }
        public async Task<int> InsertAsync(VehicleTypeModel type)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"INSERT INTO VehicleTypes (TypeName) VALUES (@TypeName)";
            return await conn.ExecuteAsync(sql, type);
        }

        public async Task<int> DeleteAsync(int id)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync("DELETE FROM VehicleTypes WHERE Id = @id", new { id });
        }

    }
}
