using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Models;
using ParkingSystem.Services;
using System.Linq;
using ParkingSystem.Helpers;
using System.Threading.Tasks;

namespace ParkingSystem.ViewModels
{
    public class ParkingFeeManagementViewModel : INotifyPropertyChanged
    {
        private readonly ParkingFeeRepository _repo = new ParkingFeeRepository();
        private readonly VehicleTypeRepository _typeRepo = new VehicleTypeRepository();

        public ObservableCollection<ParkingFeeModel> FeeList { get; set; } = new ObservableCollection<ParkingFeeModel>();
        public ObservableCollection<VehicleTypeModel> VehicleTypes { get; set; } = new ObservableCollection<VehicleTypeModel>();

        private ParkingFeeModel? _selectedFee;
        public ParkingFeeModel? SelectedFee
        {
            get => _selectedFee;
            set
            {
                _selectedFee = value;
                OnPropertyChanged(nameof(SelectedFee));
                _ = CheckCanEdit();
            }
        }

        public string SearchText { get; set; } = "";

        public ICommand SearchCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand RefreshCommand { get; }

        private bool _canEdit = false;
        public bool CanEdit
        {
            get => _canEdit;
            set { _canEdit = value; OnPropertyChanged(nameof(CanEdit)); }
        }

        public ParkingFeeManagementViewModel()
        {
            SearchCommand = new RelayCommand(async _ => await SearchAsync());
            AddCommand = new RelayCommand(_ => ShowAddDialog());
            EditCommand = new RelayCommand(_ => ShowEditDialog(), _ => CanEdit);
            DeleteCommand = new RelayCommand(async _ => await DeleteAsync(), _ => CanEdit);
            RefreshCommand = new RelayCommand(async _ => await LoadAllAsync());
            _ = LoadAllAsync();
        }

        public async Task LoadAllAsync()
        {
            FeeList.Clear();
            VehicleTypes.Clear();
            var allTypes = (await _typeRepo.GetAllAsync()).ToList();
            foreach (var t in allTypes)
                VehicleTypes.Add(t);
            foreach (var f in await _repo.GetAllAsync())
            {
                // Gán tên loại xe
                f.TypeName = allTypes.FirstOrDefault(x => x.Id == f.VehicleTypeId)?.TypeName ?? f.VehicleTypeId.ToString();
                FeeList.Add(f);
            }
            OnPropertyChanged(nameof(FeeList));
            OnPropertyChanged(nameof(VehicleTypes));
            await CheckCanEdit();
        }


        public async Task SearchAsync()
        {
            FeeList.Clear();
            var all = (await _repo.GetAllAsync()).ToList();
            var allTypes = VehicleTypes.ToList();
            foreach (var f in string.IsNullOrWhiteSpace(SearchText) ? all : all.Where(f => f.VehicleTypeId.ToString().Contains(SearchText)))
            {
                f.TypeName = allTypes.FirstOrDefault(x => x.Id == f.VehicleTypeId)?.TypeName ?? f.VehicleTypeId.ToString();
                FeeList.Add(f);
            }
            await CheckCanEdit();
        }


        public string GetVehicleTypeName(int id)
        {
            return VehicleTypes.FirstOrDefault(x => x.Id == id)?.TypeName ?? id.ToString();
        }

        private async void ShowAddDialog()
        {
            var dlg = new Views.Dialogs.AddEditParkingFeeDialog(null, VehicleTypes.ToList());
            if (dlg.ShowDialog() == true)
            {
                await LoadAllAsync();
            }
        }

        private async void ShowEditDialog()
        {
            if (SelectedFee == null) return;
            // Không cho sửa nếu đã sử dụng
            if (!CanEdit)
            {
                MessageBox.Show("Biểu phí đã được sử dụng trong nhật ký, không thể sửa!");
                return;
            }
            var dlg = new Views.Dialogs.AddEditParkingFeeDialog(SelectedFee, VehicleTypes.ToList());
            if (dlg.ShowDialog() == true)
            {
                await LoadAllAsync();
            }
        }

        private async Task DeleteAsync()
        {
            if (SelectedFee == null) return;
            // Không cho xóa nếu đã sử dụng
            if (!CanEdit)
            {
                MessageBox.Show("Biểu phí đã được sử dụng trong nhật ký, không thể xóa!");
                return;
            }
            if (MessageBox.Show($"Xác nhận xóa phí ID {SelectedFee.Id}?", "Xác nhận xóa", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _repo.DeleteAsync(SelectedFee.Id);
                await LoadAllAsync();
            }
        }

        private async Task CheckCanEdit()
        {
            if (SelectedFee == null) { CanEdit = false; return; }
            CanEdit = !await _repo.IsUsedInLogsAsync(SelectedFee.Id);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
