using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using System.Data.SQLite;
using ParkingSystem.Models;

namespace ParkingSystem.Services
{
    public class SystemLogRepository
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public async Task<int> InsertAsync(SystemLogModel log)
        {
            var sql = @"INSERT INTO SystemLogs (LogTime, Username, Action, Details)
                        VALUES (@LogTime, @Username, @Action, @Details)";
            using var conn = new SQLiteConnection(_connStr);
            return await conn.ExecuteAsync(sql, log);
        }

        public async Task<IEnumerable<SystemLogModel>> GetAllAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            return await conn.QueryAsync<SystemLogModel>("SELECT * FROM SystemLogs ORDER BY LogTime DESC");
        }
    }
}
