using System;
using System.Threading.Tasks;
using ParkingSystem.Models;
using ParkingSystem.Services;
using ParkingSystem.ViewModels; // Để lấy LoginViewModel.CurrentUsername

namespace ParkingSystem.Helpers
{
    public static class SystemLogger
    {
        public static async Task LogAsync(string action, string details)
        {
            var repo = new SystemLogRepository();
            await repo.InsertAsync(new SystemLogModel
            {
                LogTime = DateTime.Now,
                Username = LoginViewModel.CurrentUsername, // lấy từ static đã gán
                Action = action,
                Details = details
            });
        }
    }
}
