using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using System.Data.SQLite;
using ParkingSystem.Models;

namespace ParkingSystem.Services
{
    public class RFIDCardRepository
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public async Task<IEnumerable<RFIDCardModel>> GetAllAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<RFIDCardModel>("SELECT * FROM RFIDCards");
        }

        public async Task<RFIDCardModel?> GetByCardCodeAsync(string cardCode)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryFirstOrDefaultAsync<RFIDCardModel>(
                "SELECT * FROM RFIDCards WHERE CardCode = @cardCode", new { cardCode });
        }

        // Tìm theo nhiều trường, có thể lọc cả theo biển số xe
        public async Task<IEnumerable<RFIDCardModel>> SearchAsync(string searchText)
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<RFIDCardModel>(
                @"SELECT * FROM RFIDCards 
                  WHERE CardCode LIKE @q OR 
                        CardType LIKE @q OR
                        (AssignedToVehicleId IS NOT NULL AND AssignedToVehicleId IN 
                            (SELECT Id FROM Vehicles WHERE LicensePlate LIKE @q))",
                new { q = $"%{searchText}%" });
        }

        public async Task<int> InsertAsync(RFIDCardModel card)
        {
            var sql = @"INSERT INTO RFIDCards
        (CardCode, CardType, IsAssigned, AssignedToVehicleId, StartDate, ExpiryDate, IsActive)
        VALUES
        (@CardCode, @CardType, @IsAssigned, @AssignedToVehicleId, @StartDate, @ExpiryDate, @IsActive)";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, card);
        }

        public async Task<int> UpdateAsync(RFIDCardModel card)
        {
            var sql = @"UPDATE RFIDCards SET
            CardCode = @CardCode,
            CardType = @CardType,
            IsAssigned = @IsAssigned,
            AssignedToVehicleId = @AssignedToVehicleId,
            StartDate = @StartDate,
            ExpiryDate = @ExpiryDate,
            IsActive = @IsActive
            WHERE Id = @Id";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, card);
        }


        // Kiểm tra chỉ xóa nếu chưa gán cho xe, hoặc chưa có log entry/exit nào
        public async Task<int> DeleteAsync(int cardId)
        {
            using var conn = new SQLiteConnection(_connStr);
            // Kiểm tra card có đang gán xe hoặc có log chưa?
            var assigned = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM RFIDCards WHERE Id=@cardId AND IsAssigned=1", new { cardId });
            var hasLog = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM EntryExitLogs WHERE CardId=@cardId", new { cardId });
            if (assigned > 0 || hasLog > 0)
                throw new Exception("Không thể xóa thẻ đang sử dụng hoặc đã có lịch sử!");
            return await conn.ExecuteAsync("DELETE FROM RFIDCards WHERE Id = @cardId", new { cardId });
        }

        public async Task<int> AssignCardToVehicleAsync(int cardId, int vehicleId, string cardType, string startDate, string expiryDate)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"UPDATE RFIDCards SET 
                                IsAssigned = 1, 
                                AssignedToVehicleId = @vehicleId, 
                                CardType = @cardType, 
                                StartDate = @startDate, 
                                ExpiryDate = @expiryDate 
                            WHERE Id = @cardId";
            return await conn.ExecuteAsync(sql, new { cardId, vehicleId, cardType, startDate, expiryDate });
        }

        public async Task<int> UnassignCardAsync(int cardId)
        {
            using var conn = new SQLiteConnection(_connStr);
            string sql = @"UPDATE RFIDCards SET 
                                IsAssigned = 0, 
                                AssignedToVehicleId = NULL, 
                                CardType = 'Daily', 
                                StartDate = NULL, 
                                ExpiryDate = NULL 
                            WHERE Id = @cardId";
            return await conn.ExecuteAsync(sql, new { cardId });
        }

        // ---- DASHBOARD: giữ lại, KHÔNG XOÁ ----
        public async Task<int> GetActiveMonthlyCardCountAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            var today = DateTime.Today.ToString("yyyy-MM-dd");
            var count = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM RFIDCards WHERE CardType = 'Monthly' AND ExpiryDate >= @today AND IsAssigned = 1", new { today });
            return count;
        }
        public async Task<bool> HasEntryLogAsync(int cardId)
        {
            using var conn = new SQLiteConnection(_connStr);
            var count = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM EntryExitLogs WHERE CardId = @cardId", new { cardId });
            return count > 0;
        }


    }
}
