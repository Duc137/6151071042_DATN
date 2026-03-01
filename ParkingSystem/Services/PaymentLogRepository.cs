using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using System.Data.SQLite;
using ParkingSystem.Models;

namespace ParkingSystem.Services
{
    public class PaymentLogRepository
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public async Task<int> InsertAsync(PaymentLogModel log)
        {
            var sql = @"INSERT INTO PaymentLogs (LogTime, Username, CardId, VehicleId, FeeType, Amount, Note)
                        VALUES (@LogTime, @Username, @CardId, @VehicleId, @FeeType, @Amount, @Note)";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, log);
        }

        public async Task<IEnumerable<PaymentLogModel>> GetAllAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<PaymentLogModel>("SELECT * FROM PaymentLogs ORDER BY LogTime DESC");
        }
        public async Task<IEnumerable<PaymentLogModel>> GetByVehicleIdAsync(int vehicleId)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<PaymentLogModel>("SELECT * FROM PaymentLogs WHERE VehicleId = @vehicleId ORDER BY LogTime DESC", new { vehicleId });
        }

    }
}
