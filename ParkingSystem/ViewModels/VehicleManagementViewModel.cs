using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Models;
using ParkingSystem.Services;
using ParkingSystem.Helpers;
using OfficeOpenXml;
using OfficeOpenXml.Style;


namespace ParkingSystem.ViewModels
{
    public class VehicleManagementViewModel : INotifyPropertyChanged
    {
        private readonly VehicleRepository _vehicleRepo = new VehicleRepository();
        private readonly VehicleTypeRepository _typeRepo = new VehicleTypeRepository();
        private readonly RFIDCardRepository _cardRepo = new RFIDCardRepository();

        public ObservableCollection<VehicleModel> Vehicles { get; set; } = new ObservableCollection<VehicleModel>();
        private VehicleModel? _selectedVehicle;
        public VehicleModel? SelectedVehicle
        {
            get => _selectedVehicle;
            set { _selectedVehicle = value; OnPropertyChanged(nameof(SelectedVehicle)); }
        }

        public string SearchText { get; set; } = "";
        public ICommand SearchCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ShowHistoryCommand { get; }
        public ICommand ExportExcelCommand { get; }
        public ICommand ManageVehicleTypeCommand { get; }

        public ObservableCollection<VehicleTypeModel> VehicleTypeList { get; set; } = new ObservableCollection<VehicleTypeModel>();
        private VehicleTypeModel? _selectedVehicleType;
        public VehicleTypeModel? SelectedVehicleType
        {
            get => _selectedVehicleType;
            set { _selectedVehicleType = value; OnPropertyChanged(nameof(SelectedVehicleType)); }
        }

        private string _selectedCardStatus = "Tất cả";
        public string SelectedCardStatus
        {
            get => _selectedCardStatus;
            set { _selectedCardStatus = value; OnPropertyChanged(nameof(SelectedCardStatus)); }
        }


        public VehicleManagementViewModel()
        {
            SearchCommand = new RelayCommand(async _ => await SearchAsync());
            AddCommand = new RelayCommand(_ => ShowAddDialog());
            EditCommand = new RelayCommand(_ => ShowEditDialog(), _ => SelectedVehicle != null);
            DeleteCommand = new RelayCommand(async _ => await DeleteAsync(), _ => SelectedVehicle != null);
            ShowHistoryCommand = new RelayCommand(_ => ShowHistoryDialog(), _ => SelectedVehicle != null);
            ExportExcelCommand = new RelayCommand(async _ => await ExportToExcel());
            ManageVehicleTypeCommand = new RelayCommand(_ => ShowManageVehicleTypeDialog());
            VehicleTypeList = new ObservableCollection<VehicleTypeModel>(new VehicleTypeRepository().GetAllAsync().Result);
            _ = LoadAllAsync();
        }

        public async Task LoadAllAsync()
        {
            Vehicles.Clear();
            var all = await _vehicleRepo.GetAllAsync();
            foreach (var v in all) Vehicles.Add(v);
        }

        public async Task SearchAsync()
        {
            Vehicles.Clear();
            var all = (await _vehicleRepo.GetAllAsync()).ToList();

            // Lọc theo từ khóa tìm kiếm
            var filtered = all.Where(x =>
                string.IsNullOrWhiteSpace(SearchText) ||
                x.LicensePlate.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                x.OwnerName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                x.IdentityNumber.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

            // Lọc theo loại xe
            if (SelectedVehicleType != null)
                filtered = filtered.Where(x => x.VehicleTypeId == SelectedVehicleType.Id);

            // Lọc theo trạng thái thẻ tháng
            if (!string.IsNullOrWhiteSpace(SelectedCardStatus) && SelectedCardStatus != "Tất cả")
            {
                // Giả sử bạn có _cardRepo = new RFIDCardRepository();
                var cards = (await new RFIDCardRepository().GetAllAsync()).ToList();
                if (SelectedCardStatus == "Có thẻ tháng")
                {
                    filtered = filtered.Where(v => cards.Any(c =>
                        c.AssignedToVehicleId == v.Id && c.CardType == "Monthly" && c.IsActive));
                }
                else if (SelectedCardStatus == "Chưa có thẻ tháng")
                {
                    filtered = filtered.Where(v => !cards.Any(c =>
                        c.AssignedToVehicleId == v.Id && c.CardType == "Monthly" && c.IsActive));
                }
            }

            foreach (var v in filtered)
                Vehicles.Add(v);
        }

        private async void ShowAddDialog()
        {
            var dlg = new ParkingSystem.Views.Dialogs.AddEditVehicleDialog(null);
            if (dlg.ShowDialog() == true)
            {
                await LoadAllAsync();
            }
        }
        private void ShowManageVehicleTypeDialog()
        {
            var dlg = new ParkingSystem.Views.Dialogs.ManageVehicleTypeDialog();
            dlg.ShowDialog();
            // Sau khi chỉnh sửa loại xe, reload lại danh sách loại xe và load lại phương tiện nếu cần
            VehicleTypeList = new ObservableCollection<VehicleTypeModel>(new VehicleTypeRepository().GetAllAsync().Result);
            _ = LoadAllAsync();
        }

        private async void ShowEditDialog()
        {
            if (SelectedVehicle == null) return;
            // Kiểm tra nếu xe có thẻ tháng hoạt động thì không cho sửa biển số
            var activeMonthlyCard = (await _cardRepo.GetAllAsync())
                .FirstOrDefault(c => c.CardType == "Monthly" && c.IsActive && c.AssignedToVehicleId == SelectedVehicle.Id);
            var dlg = new ParkingSystem.Views.Dialogs.AddEditVehicleDialog(SelectedVehicle, activeMonthlyCard != null);
            if (dlg.ShowDialog() == true)
            {
                await LoadAllAsync();
            }
        }

        private async Task DeleteAsync()
        {
            if (SelectedVehicle == null) return;
            // Không cho xóa nếu xe này còn thẻ tháng đang hoạt động
            var activeMonthlyCard = (await _cardRepo.GetAllAsync())
                .FirstOrDefault(c => c.CardType == "Monthly" && c.IsActive && c.AssignedToVehicleId == SelectedVehicle.Id);
            if (activeMonthlyCard != null)
            {
                MessageBox.Show("Không thể xóa xe còn thẻ tháng đang hoạt động!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show("Bạn chắc chắn muốn xóa phương tiện này?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                await _vehicleRepo.DeleteAsync(SelectedVehicle.Id);
                await LoadAllAsync();
            }
        }
        private void ShowHistoryDialog()
        {
            if (SelectedVehicle == null) return;
            var dlg = new ParkingSystem.Views.Dialogs.VehicleHistoryDialog(SelectedVehicle.Id);
            dlg.ShowDialog();
        }
        private async Task ExportToExcel()
        {
            try
            {
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel Files (*.xlsx)|*.xlsx",
                    FileName = "DanhSachPhuongTien.xlsx"
                };
                if (dialog.ShowDialog() != true) return;

                // Lấy loại xe 1 lần (ID->Name)
                var vehicleTypes = (await _typeRepo.GetAllAsync()).ToDictionary(x => x.Id, x => x.TypeName);

                OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
                using (var package = new ExcelPackage())
                {
                    var ws = package.Workbook.Worksheets.Add("PhuongTien");

                    // Header
                    ws.Cells[1, 1].Value = "ID";
                    ws.Cells[1, 2].Value = "Biển số";
                    ws.Cells[1, 3].Value = "Chủ xe";
                    ws.Cells[1, 4].Value = "Căn cước";
                    ws.Cells[1, 5].Value = "Loại xe";
                    ws.Cells[1, 6].Value = "Địa chỉ";
                    ws.Cells[1, 7].Value = "Số điện thoại";
                    ws.Cells[1, 8].Value = "Ngày tạo";
                    ws.Cells[1, 9].Value = "Ảnh mặt";
                    ws.Cells[1, 10].Value = "Embedding";

                    // Ghi dữ liệu
                    int row = 2;
                    foreach (var v in Vehicles)
                    {
                        ws.Cells[row, 1].Value = v.Id;
                        ws.Cells[row, 2].Value = v.LicensePlate;
                        ws.Cells[row, 3].Value = v.OwnerName;
                        ws.Cells[row, 4].Value = v.IdentityNumber;
                        ws.Cells[row, 5].Value = vehicleTypes.TryGetValue(v.VehicleTypeId, out var typeName) ? typeName : v.VehicleTypeId.ToString();
                        ws.Cells[row, 6].Value = v.Address;
                        ws.Cells[row, 7].Value = v.Phone;
                        ws.Cells[row, 8].Value = v.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
                        ws.Cells[row, 9].Value = v.RegisterPath;
                        ws.Cells[row, 10].Value = v.EmbeddingPath;
                        row++;
                    }
                    ws.Cells[ws.Dimension.Address].AutoFitColumns();
                    // Save file
                    package.SaveAs(new System.IO.FileInfo(dialog.FileName));
                }
                MessageBox.Show("Xuất Excel thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi xuất Excel: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
