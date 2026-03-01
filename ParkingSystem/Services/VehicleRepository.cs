using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using System.Data.SQLite;
using ParkingSystem.Models;

namespace ParkingSystem.Services
{
    public class VehicleRepository
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public async Task<IEnumerable<VehicleModel>> GetAllAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<VehicleModel>("SELECT * FROM Vehicles");
        }

        public async Task<VehicleModel?> GetByLicensePlateAsync(string licensePlate)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<VehicleModel>(
                "SELECT * FROM Vehicles WHERE LicensePlate = @licensePlate", new { licensePlate });
        }

        public async Task<VehicleModel?> GetByIdentityNumberAsync(string identityNumber)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<VehicleModel>(
                "SELECT * FROM Vehicles WHERE IdentityNumber = @identityNumber", new { identityNumber });
        }

        public async Task<int> InsertAsync(VehicleModel vehicle)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"INSERT INTO Vehicles (LicensePlate, OwnerName, Address, Phone, IdentityNumber, VehicleTypeId, EmbeddingPath, RegisterPath)
                   VALUES (@LicensePlate, @OwnerName, @Address, @Phone, @IdentityNumber, @VehicleTypeId, @EmbeddingPath, @RegisterPath)";
            return await conn.ExecuteAsync(sql, vehicle);
        }
        public async Task<int> UpdateAsync(VehicleModel vehicle)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"UPDATE Vehicles SET
            OwnerName = @OwnerName,
            Address = @Address,
            Phone = @Phone,
            IdentityNumber = @IdentityNumber,
            VehicleTypeId = @VehicleTypeId,
            EmbeddingPath = @EmbeddingPath,
            RegisterPath = @RegisterPath
            WHERE Id = @Id";
            return await conn.ExecuteAsync(sql, vehicle);
        }
        public async Task<int> DeleteAsync(int vehicleId)
        {
            using var conn = new SQLiteConnection(_connStr);
            // Bạn nên kiểm tra phương tiện này có còn thẻ tháng gán không, nếu không cần thì chỉ xóa đơn giản như bên dưới:
            return await conn.ExecuteAsync("DELETE FROM Vehicles WHERE Id = @id", new { id = vehicleId });
        }
        public async Task<VehicleModel?> GetByIdAsync(int id)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<VehicleModel>(
                "SELECT * FROM Vehicles WHERE Id = @id", new { id });
        }


    }
}
