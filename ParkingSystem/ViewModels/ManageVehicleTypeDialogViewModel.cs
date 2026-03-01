using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Helpers;
using ParkingSystem.Models;
using ParkingSystem.Services;

namespace ParkingSystem.ViewModels
{
    public class ManageVehicleTypeDialogViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<VehicleTypeModel> VehicleTypes { get; set; }
        public VehicleTypeModel? SelectedType { get; set; }
        public string NewTypeName { get; set; } = "";

        public ICommand AddCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand CloseCommand { get; }

        public Action? CloseAction { get; set; }

        public ManageVehicleTypeDialogViewModel()
        {
            VehicleTypes = new ObservableCollection<VehicleTypeModel>(new VehicleTypeRepository().GetAllAsync().Result);
            AddCommand = new RelayCommand(async _ => await AddAsync());
            DeleteCommand = new RelayCommand(async _ => await DeleteAsync());
            CloseCommand = new RelayCommand(_ => CloseAction?.Invoke());
        }

        private async Task AddAsync()
        {
            if (string.IsNullOrWhiteSpace(NewTypeName))
            {
                MessageBox.Show("Nhập tên loại xe!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            // Kiểm tra trùng tên
            if (VehicleTypes.Any(t => t.TypeName.Equals(NewTypeName, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("Tên loại xe đã tồn tại!", "Trùng loại xe", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var repo = new VehicleTypeRepository();
            await repo.InsertAsync(new VehicleTypeModel { TypeName = NewTypeName.Trim() });
            VehicleTypes.Clear();
            foreach (var t in await repo.GetAllAsync()) VehicleTypes.Add(t);
            NewTypeName = "";
            OnPropertyChanged(nameof(NewTypeName));
        }

        private async Task DeleteAsync()
        {
            if (SelectedType == null) return;
            // Kiểm tra loại xe này còn xe nào đang sử dụng không
            var vRepo = new VehicleRepository();
            var any = (await vRepo.GetAllAsync()).Any(v => v.VehicleTypeId == SelectedType.Id);
            if (any)
            {
                MessageBox.Show("Không thể xóa loại xe còn phương tiện sử dụng!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var confirm = MessageBox.Show("Bạn chắc chắn muốn xóa loại xe này?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;
            var repo = new VehicleTypeRepository();
            await repo.DeleteAsync(SelectedType.Id);
            VehicleTypes.Clear();
            foreach (var t in await repo.GetAllAsync()) VehicleTypes.Add(t);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
