using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Helpers;
using ParkingSystem.Models;
using ParkingSystem.Services;

namespace ParkingSystem.ViewModels
{
    public class AddEditParkingFeeDialogViewModel : INotifyPropertyChanged
    {
        public ParkingFeeModel Fee { get; set; }
        public List<VehicleTypeModel> VehicleTypes { get; set; }
        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action? CloseAction { get; set; }
        public bool? DialogResult { get; set; }

        public AddEditParkingFeeDialogViewModel(ParkingFeeModel? fee, List<VehicleTypeModel> vehicleTypes)
        {
            Fee = fee != null ? new ParkingFeeModel
            {
                Id = fee.Id,
                VehicleTypeId = fee.VehicleTypeId,
                DailyFee = fee.DailyFee,
                OvernightFee = fee.OvernightFee,
                MonthlyCardFee = fee.MonthlyCardFee,
                MonthlyCardRenewalFee = fee.MonthlyCardRenewalFee,
                LostCardFee = fee.LostCardFee,
                CreatedAt = fee.CreatedAt
            } : new ParkingFeeModel { CreatedAt = DateTime.Now };
            VehicleTypes = vehicleTypes;
            SaveCommand = new RelayCommand(async _ => await SaveAsync());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        private async System.Threading.Tasks.Task SaveAsync()
        {
            if (Fee.VehicleTypeId <= 0
                || Fee.DailyFee < 0
                || Fee.OvernightFee < 0
                || Fee.MonthlyCardFee < 0
                || Fee.MonthlyCardRenewalFee < 0
                || Fee.LostCardFee < 0)
            {
                MessageBox.Show("Vui lòng nhập số hợp lệ cho các trường phí!", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var repo = new ParkingFeeRepository();
            if (Fee.Id > 0)
                await repo.UpdateAsync(Fee);
            else
                await repo.InsertAsync(Fee);
            DialogResult = true;
            CloseAction?.Invoke();
        }

        private void Cancel()
        {
            DialogResult = false;
            CloseAction?.Invoke();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
