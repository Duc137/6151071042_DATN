using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Helpers;
using ParkingSystem.Models;
using ParkingSystem.Services;

namespace ParkingSystem.ViewModels
{
    public class RFIDCardManagementViewModel : INotifyPropertyChanged
    {
        private readonly RFIDCardRepository _repo = new RFIDCardRepository();
        private readonly VehicleRepository _vehicleRepo = new VehicleRepository();

        public ObservableCollection<RFIDCardModel> Cards { get; set; } = new ObservableCollection<RFIDCardModel>();

        private RFIDCardModel? _selectedCard;
        public RFIDCardModel? SelectedCard
        {
            get => _selectedCard;
            set
            {
                _selectedCard = value;
                OnPropertyChanged(nameof(SelectedCard));
                OnPropertyChanged(nameof(CanDelete));
                OnPropertyChanged(nameof(CanRevoke));
                OnPropertyChanged(nameof(CanRenew));
                OnPropertyChanged(nameof(CanLost));
                OnPropertyChanged(nameof(CanEdit));

                // refresh IsEnabled + CanExecute
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string SearchText { get; set; } = "";

        public ICommand SearchCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }          // ✅ THÊM
        public ICommand DeleteCommand { get; }
        public ICommand RevokeCommand { get; }
        public ICommand RenewCommand { get; }
        public ICommand LostCommand { get; }

        // Logic control
        public bool CanRenew => SelectedCard != null && SelectedCard.CardType == "Monthly" && SelectedCard.IsActive;
        public bool CanLost => SelectedCard != null && SelectedCard.CardType == "Monthly" && SelectedCard.IsActive;

        // ✅ tránh dùng .Result gây freeze UI -> chuyển CanDelete dựa trên SelectedCard != null
        // và check thật sự trong DeleteAsync (đã có check hasLogs).
        public bool CanDelete => SelectedCard != null;

        public bool CanEdit => SelectedCard != null;  // ✅ THÊM

        public bool CanRevoke => SelectedCard != null &&
            ((SelectedCard.CardType == "Monthly" && SelectedCard.IsActive) ||
             (SelectedCard.CardType == "Daily" && SelectedCard.IsActive));

        private bool _showExpiredOnly;
        public bool ShowExpiredOnly
        {
            get => _showExpiredOnly;
            set
            {
                if (_showExpiredOnly != value)
                {
                    _showExpiredOnly = value;
                    OnPropertyChanged(nameof(ShowExpiredOnly));
                    _ = LoadAllAsync();
                }
            }
        }

        public RFIDCardManagementViewModel()
        {
            SearchCommand = new RelayCommand(async _ => await SearchAsync());
            AddCommand = new RelayCommand(_ => ShowAddDialog());

            EditCommand = new RelayCommand(_ => ShowEditDialog(), _ => CanEdit); // ✅ THÊM

            DeleteCommand = new RelayCommand(async _ => await DeleteAsync(), _ => SelectedCard != null);
            RevokeCommand = new RelayCommand(async _ => await RevokeAsync(), _ => CanRevoke);
            RenewCommand = new RelayCommand(async _ => await RenewAsync(), _ => CanRenew);
            LostCommand = new RelayCommand(async _ => await LostAsync(), _ => CanLost);

            _ = LoadAllAsync();
        }

        public async Task LoadAllAsync()
        {
            Cards.Clear();

            var vehicles = (await _vehicleRepo.GetAllAsync()).ToList();
            var vehicleDict = vehicles.ToDictionary(v => v.Id, v => v.LicensePlate);

            var allCards = await _repo.GetAllAsync();
            foreach (var c in allCards)
            {
                if (c.AssignedToVehicleId != null && vehicleDict.TryGetValue(c.AssignedToVehicleId.Value, out var licensePlate))
                    c.AssignedLicensePlate = licensePlate;
                else
                    c.AssignedLicensePlate = null;

                if (ShowExpiredOnly)
                {
                    if (c.IsExpired) Cards.Add(c);
                }
                else
                {
                    Cards.Add(c);
                }
            }

            CommandManager.InvalidateRequerySuggested();
        }

        public async Task SearchAsync()
        {
            Cards.Clear();

            var vehicles = (await _vehicleRepo.GetAllAsync()).ToList();
            var vehicleDict = vehicles.ToDictionary(v => v.Id, v => v.LicensePlate);

            var items = string.IsNullOrWhiteSpace(SearchText)
                ? await _repo.GetAllAsync()
                : await _repo.SearchAsync(SearchText.Trim());

            foreach (var c in items)
            {
                if (c.AssignedToVehicleId != null && vehicleDict.TryGetValue(c.AssignedToVehicleId.Value, out var licensePlate))
                    c.AssignedLicensePlate = licensePlate;
                else
                    c.AssignedLicensePlate = null;

                Cards.Add(c);
            }

            CommandManager.InvalidateRequerySuggested();
        }

        private async void ShowAddDialog()
        {
            var dlg = new ParkingSystem.Views.Dialogs.AddEditRFIDCardDialog(null);
            if (dlg.ShowDialog() == true)
            {
                var vm = dlg.DataContext as ViewModels.AddEditRFIDCardDialogViewModel;
                if (vm?.Card != null)
                {
                    vm.Card.IsAssigned = vm.Card.CardType == "Monthly" && vm.Card.AssignedToVehicleId != null;
                    await _repo.InsertAsync(vm.Card);

                    await SystemLogger.LogAsync("Thêm thẻ",
                        $"Mã: {vm.Card.CardCode}, Loại: {vm.Card.CardType}, Biển số: {vm.Card.AssignedLicensePlate ?? "N/A"}");

                    await LoadAllAsync();
                }
            }
        }

        // ✅ THÊM: SỬA THẺ
        private async void ShowEditDialog()
        {
            try
            {
                if (SelectedCard == null)
                {
                    MessageBox.Show("Bạn chưa chọn thẻ!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // clone để cancel không ảnh hưởng DataGrid
                var editingCard = SelectedCard.Clone();

                // Mở dialog sửa
                // (dùng overload 1 tham số là đủ; overload 2 tham số dành cho mất thẻ)
                var dlg = new ParkingSystem.Views.Dialogs.AddEditRFIDCardDialog(editingCard);

                if (dlg.ShowDialog() == true)
                {
                    var vm = dlg.DataContext as AddEditRFIDCardDialogViewModel;
                    if (vm?.Card == null) return;

                    vm.Card.IsAssigned = vm.Card.CardType == "Monthly" && vm.Card.AssignedToVehicleId != null;

                    await _repo.UpdateAsync(vm.Card);

                    await SystemLogger.LogAsync("Sửa thẻ",
                        $"Id={vm.Card.Id}, Mã={vm.Card.CardCode}, Loại={vm.Card.CardType}, Biển số={vm.Card.AssignedLicensePlate ?? "N/A"}, Active={vm.Card.IsActive}");

                    MessageBox.Show("Cập nhật thẻ thành công.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadAllAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không mở được dialog sửa: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task DeleteAsync()
        {
            if (SelectedCard == null) return;

            bool hasLogs = await _repo.HasEntryLogAsync(SelectedCard.Id);
            if (hasLogs)
            {
                MessageBox.Show("Không thể xóa thẻ đã từng sử dụng trong lịch sử vào/ra.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show("Bạn chắc chắn muốn xóa thẻ này?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _repo.DeleteAsync(SelectedCard.Id);

                    await SystemLogger.LogAsync("Xóa thẻ",
                        $"Mã: {SelectedCard.CardCode}, Loại: {SelectedCard.CardType}, Biển số: {SelectedCard.AssignedLicensePlate ?? "N/A"}");

                    MessageBox.Show("Đã xóa thẻ thành công.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadAllAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi xóa thẻ: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async Task RevokeAsync()
        {
            if (SelectedCard == null) return;

            if (SelectedCard.CardType == "Daily")
            {
                MessageBox.Show("Thẻ ngày chỉ được phép xóa, không thể thu hồi.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!SelectedCard.IsActive)
            {
                MessageBox.Show("Thẻ không hoạt động không thể thu hồi!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show("Bạn chắc chắn muốn thu hồi thẻ này? Thẻ sẽ không sử dụng được nữa.", "Xác nhận thu hồi",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm == MessageBoxResult.Yes)
            {
                try
                {
                    SelectedCard.IsActive = false;
                    await _repo.UpdateAsync(SelectedCard);

                    await SystemLogger.LogAsync("Thu hồi thẻ",
                        $"Mã: {SelectedCard.CardCode}, Loại: {SelectedCard.CardType}, Biển số: {SelectedCard.AssignedLicensePlate ?? "N/A"}");

                    MessageBox.Show("Đã thu hồi thẻ thành công.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadAllAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi khi thu hồi thẻ: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ======== GIA HẠN, MẤT THẺ (GIỮ NGUYÊN CODE CỦA BẠN) =========
        private async Task RenewAsync()
        {
            if (SelectedCard == null) return;

            var vehicleRepo = new VehicleRepository();
            var vehicle = await vehicleRepo.GetByLicensePlateAsync(SelectedCard.AssignedLicensePlate ?? "");
            int vehicleTypeId = vehicle?.VehicleTypeId ?? 1;

            var feeRepo = new ParkingFeeRepository();
            var fee = await feeRepo.GetLatestByVehicleTypeIdAsync(vehicleTypeId);
            if (fee == null)
            {
                MessageBox.Show("Không tìm thấy cấu hình phí!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var vm = new ParkingSystem.ViewModels.RenewExpiryDateDialogViewModel(
                string.IsNullOrWhiteSpace(SelectedCard.ExpiryDate) ? DateTime.Today : DateTime.Parse(SelectedCard.ExpiryDate),
                fee.MonthlyCardRenewalFee,
                fee.DailyFee
            );

            var dlg = new ParkingSystem.Views.Dialogs.RenewExpiryDateDialog();
            dlg.DataContext = vm;

            vm.CloseAction = async (bool ok) =>
            {
                dlg.DialogResult = ok;
                dlg.Close();

                if (ok && vm.NewExpiryDate.HasValue)
                {
                    var oldExpiry = SelectedCard.ExpiryDate;
                    SelectedCard.ExpiryDate = vm.NewExpiryDate?.ToString("yyyy-MM-dd");
                    await _repo.UpdateAsync(SelectedCard);

                    await new PaymentLogRepository().InsertAsync(new PaymentLogModel
                    {
                        LogTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        Username = CurrentUser.Username,
                        CardId = SelectedCard.Id,
                        VehicleId = SelectedCard.AssignedToVehicleId,
                        FeeType = "Gia hạn thẻ tháng",
                        Amount = vm.TotalFee,
                        Note = $"Gia hạn từ {oldExpiry} đến {SelectedCard.ExpiryDate} (Phí gia hạn: {vm.RenewalFee}, trễ: {vm.LateFee})"
                    });

                    await SystemLogger.LogAsync(
                        "Gia hạn thẻ",
                        $"Mã: {SelectedCard.CardCode}, Biển số: {SelectedCard.AssignedLicensePlate ?? "N/A"}, Từ: {oldExpiry} -> Đến: {SelectedCard.ExpiryDate}, Phí: {vm.TotalFee:N0} VNĐ"
                    );

                    MessageBox.Show($"Gia hạn thẻ thành công! Tổng phí: {vm.TotalFee:N0} VNĐ", "Thành công",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    await LoadAllAsync();
                }
            };

            dlg.ShowDialog();
        }

        private async Task LostAsync()
        {
            if (SelectedCard == null) return;

            var confirm = MessageBox.Show("Xác nhận mất thẻ này? Thẻ sẽ bị thu hồi và bạn sẽ cấp lại thẻ mới cho chủ xe này.",
                "Mất thẻ", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            SelectedCard.IsActive = false;
            await _repo.UpdateAsync(SelectedCard);
            await SystemLogger.LogAsync("Mất thẻ", $"Mã: {SelectedCard.CardCode}, Biển số: {SelectedCard.AssignedLicensePlate ?? "N/A"}");

            var vehicleRepo = new VehicleRepository();
            var vehicle = await vehicleRepo.GetByLicensePlateAsync(SelectedCard.AssignedLicensePlate ?? "");
            int vehicleTypeId = vehicle?.VehicleTypeId ?? 1;

            var feeRepo = new ParkingFeeRepository();
            var fee = await feeRepo.GetLatestByVehicleTypeIdAsync(vehicleTypeId);
            int lostFee = fee?.LostCardFee ?? 0;

            if (lostFee > 0)
            {
                await new PaymentLogRepository().InsertAsync(new PaymentLogModel
                {
                    LogTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Username = CurrentUser.Username,
                    CardId = SelectedCard.Id,
                    VehicleId = SelectedCard.AssignedToVehicleId,
                    FeeType = "Phí mất thẻ tháng",
                    Amount = lostFee,
                    Note = "Khách báo mất thẻ, thu phí phát hành lại"
                });
            }

            MessageBox.Show("Đã thu hồi thẻ bị mất. Hãy cấp lại thẻ mới cho khách!", "Thành công",
                MessageBoxButton.OK, MessageBoxImage.Information);

            var newCard = SelectedCard.Clone();
            newCard.Id = 0;
            newCard.CardCode = "";
            newCard.IsActive = true;
            newCard.StartDate = DateTime.Today.ToString("yyyy-MM-dd");

            var addDialog = new ParkingSystem.Views.Dialogs.AddEditRFIDCardDialog(newCard, true);
            if (addDialog.ShowDialog() == true)
            {
                var vm = addDialog.DataContext as ViewModels.AddEditRFIDCardDialogViewModel;
                if (vm?.Card != null)
                {
                    vm.Card.IsAssigned = vm.Card.CardType == "Monthly" && vm.Card.AssignedToVehicleId != null;
                    await _repo.InsertAsync(vm.Card);

                    await SystemLogger.LogAsync("Cấp lại thẻ sau mất thẻ",
                        $"Mã mới: {vm.Card.CardCode}, Biển số: {vm.Card.AssignedLicensePlate ?? "N/A"}");

                    await LoadAllAsync();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public static class RFIDCardModelExtensions
    {
        public static RFIDCardModel Clone(this RFIDCardModel source)
        {
            return new RFIDCardModel
            {
                Id = source.Id,
                CardCode = source.CardCode,
                CardType = source.CardType,
                IsAssigned = source.IsAssigned,
                AssignedToVehicleId = source.AssignedToVehicleId,
                AssignedLicensePlate = source.AssignedLicensePlate,
                StartDate = source.StartDate,
                ExpiryDate = source.ExpiryDate,
                IsActive = source.IsActive,
            };
        }
    }
}
