using System.Collections.ObjectModel;
using ParkingSystem.Models;
using ParkingSystem.Services;

namespace ParkingSystem.ViewModels
{
    public class VehicleHistoryDialogViewModel
    {
        public ObservableCollection<RFIDCardModel> RFIDCardHistory { get; set; } = new();
        public ObservableCollection<PaymentLogModel> PaymentLogHistory { get; set; } = new();

        public VehicleHistoryDialogViewModel(int vehicleId)
        {
            LoadHistory(vehicleId);
        }

        private async void LoadHistory(int vehicleId)
        {
            var cardRepo = new RFIDCardRepository();
            var paymentRepo = new PaymentLogRepository();

            var cards = await cardRepo.GetAllAsync();
            foreach (var c in cards)
                if (c.AssignedToVehicleId == vehicleId)
                    RFIDCardHistory.Add(c);

            var logs = await paymentRepo.GetByVehicleIdAsync(vehicleId);
            foreach (var log in logs)
                PaymentLogHistory.Add(log);
        }
    }
}
