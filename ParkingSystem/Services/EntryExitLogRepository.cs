using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using System.Data.SQLite;
using ParkingSystem.Models;

namespace ParkingSystem.Services
{
    public class EntryExitLogRepository
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public async Task<IEnumerable<EntryExitLogModel>> GetAllAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<EntryExitLogModel>("SELECT * FROM EntryExitLogs");
        }

        public async Task<IEnumerable<EntryExitLogModel>> GetByDateAsync(string day)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"SELECT * FROM EntryExitLogs WHERE EntryTime LIKE @day || '%' OR ExitTime LIKE @day || '%'";
            return await conn.QueryAsync<EntryExitLogModel>(sql, new { day });
        }
        public async Task<int> GetVehiclesInParkingAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            var count = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM EntryExitLogs WHERE ExitTime IS NULL");
            return count;
        }

        public async Task<int> GetEntryCountTodayAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            var today = DateTime.Today.ToString("yyyy-MM-dd");
            var count = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM EntryExitLogs WHERE EntryTime LIKE @today || '%'", new { today });
            return count;
        }

        public async Task<int> GetRevenueTodayAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            var today = DateTime.Today.ToString("yyyy-MM-dd");
            var sum = await conn.ExecuteScalarAsync<int>(
                "SELECT IFNULL(SUM(FeeCharged), 0) FROM EntryExitLogs WHERE ExitTime LIKE @today || '%'", new { today });
            return sum;
        }
        public async Task<int> InsertAsync(EntryExitLogModel log)
        {
            string sql = @"INSERT INTO EntryExitLogs
        (CardId, VehicleId, EntryTime, ExitTime, FeeCharged, HandledByUserId, CameraSnapshotPath, IsOvernight, EntryPlate, ExitPlate)
        VALUES
        (@CardId, @VehicleId, @EntryTime, @ExitTime, @FeeCharged, @HandledByUserId, @CameraSnapshotPath, @IsOvernight, @EntryPlate, @ExitPlate)";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, log);
        }

        public async Task<int> UpdateAsync(EntryExitLogModel log)
        {
            string sql = @"UPDATE EntryExitLogs SET
        ExitTime = @ExitTime,
        FeeCharged = @FeeCharged,
        HandledByUserId = @HandledByUserId,
        CameraSnapshotPath = @CameraSnapshotPath,
        IsOvernight = @IsOvernight,
        ExitPlate = @ExitPlate
        WHERE Id = @Id";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, log);
        }
        public async Task<int> GetExitCountTodayAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            var today = DateTime.Today.ToString("yyyy-MM-dd");
            var count = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM EntryExitLogs WHERE ExitTime LIKE @today || '%'", new { today });
            return count;
        }


    }
}
