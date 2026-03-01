using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using System.Data.SQLite;
using ParkingSystem.Models;

namespace ParkingSystem.Services
{
    public class ParkingFeeRepository
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public async Task<IEnumerable<ParkingFeeModel>> GetAllAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<ParkingFeeModel>("SELECT * FROM ParkingFees");
        }

        public async Task<ParkingFeeModel?> GetByVehicleTypeIdAsync(int vehicleTypeId)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<ParkingFeeModel>(
                "SELECT * FROM ParkingFees WHERE VehicleTypeId = @vehicleTypeId",
                new { vehicleTypeId });
        }
        public async Task<int> InsertAsync(ParkingFeeModel fee)
        {
            var sql = @"INSERT INTO ParkingFees (VehicleTypeId, DailyFee, OvernightFee, MonthlyCardFee, MonthlyCardRenewalFee, LostCardFee, CreatedAt)
            VALUES (@VehicleTypeId, @DailyFee, @OvernightFee, @MonthlyCardFee, @MonthlyCardRenewalFee, @LostCardFee, @CreatedAt)";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, fee);
        }
        public async Task<int> UpdateAsync(ParkingFeeModel fee)
        {
            var sql = @"UPDATE ParkingFees SET
            DailyFee = @DailyFee,
            OvernightFee = @OvernightFee,
            MonthlyCardFee = @MonthlyCardFee,
            MonthlyCardRenewalFee = @MonthlyCardRenewalFee,
            LostCardFee = @LostCardFee
            WHERE Id = @Id";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, fee);
        }
        public async Task<int> DeleteAsync(int id)
        {
            var sql = @"DELETE FROM ParkingFees WHERE Id = @id";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, new { id });
        }
        // Lấy bản giá mới nhất theo VehicleTypeId
        public async Task<ParkingFeeModel?> GetLatestByVehicleTypeIdAsync(int vehicleTypeId)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"SELECT * FROM ParkingFees 
                   WHERE VehicleTypeId = @vehicleTypeId 
                   ORDER BY datetime(CreatedAt) DESC LIMIT 1";
            return await conn.QueryFirstOrDefaultAsync<ParkingFeeModel>(sql, new { vehicleTypeId });
        }
        public async Task<bool> IsUsedInLogsAsync(int feeId)
        {
            using var conn = new SQLiteConnection(_connStr);
            // Lấy VehicleTypeId từ bảng ParkingFees
            var vtId = await conn.ExecuteScalarAsync<int>("SELECT VehicleTypeId FROM ParkingFees WHERE Id=@feeId", new { feeId });
            // Kiểm tra có EntryExitLogs với loại xe này chưa
            var count = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM EntryExitLogs WHERE VehicleId IN (SELECT Id FROM Vehicles WHERE VehicleTypeId = @vtId)", new { vtId });
            return count > 0;
        }


    }
}
