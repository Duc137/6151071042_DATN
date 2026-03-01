using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Models;
using ParkingSystem.Services;
using System.Linq;
using System.Threading.Tasks;
using ParkingSystem.Helpers;

namespace ParkingSystem.ViewModels
{
    public class AddEditRFIDCardDialogViewModel : INotifyPropertyChanged
    {
        public RFIDCardModel Card { get; set; }
        public string[] CardTypeList { get; } = new[] { "Daily", "Monthly" };

        private string? _assignedLicensePlate;
        public string? AssignedLicensePlate
        {
            get => _assignedLicensePlate;
            set
            {
                if (_assignedLicensePlate != value)
                {
                    _assignedLicensePlate = value;
                    OnPropertyChanged(nameof(AssignedLicensePlate));
                    UpdateVehicleInfo();
                    UpdateFee();
                }
            }
        }

        // trạng thái cấp lại thẻ
        private bool _isLostCardReissue;
        public bool IsLostCardReissue
        {
            get => _isLostCardReissue;
            set
            {
                _isLostCardReissue = value;
                OnPropertyChanged(nameof(IsLostCardReissue));
                UpdateFee();
            }
        }

        // Thông tin xe
        private string _vehicleOwnerName = "";
        public string VehicleOwnerName { get => _vehicleOwnerName; set { _vehicleOwnerName = value; OnPropertyChanged(nameof(VehicleOwnerName)); } }
        private string _vehicleTypeName = "";
        public string VehicleTypeName { get => _vehicleTypeName; set { _vehicleTypeName = value; OnPropertyChanged(nameof(VehicleTypeName)); } }
        private string _vehicleIdentityNumber = "";
        public string VehicleIdentityNumber { get => _vehicleIdentityNumber; set { _vehicleIdentityNumber = value; OnPropertyChanged(nameof(VehicleIdentityNumber)); } }
        public bool IsVehicleValid { get => _isVehicleValid; set { _isVehicleValid = value; OnPropertyChanged(nameof(IsVehicleValid)); } }
        private bool _isVehicleValid = false;

        // Phí
        private int _totalFee, _monthlyFee, _lostCardFee;
        public int TotalFee { get => _totalFee; set { _totalFee = value; OnPropertyChanged(nameof(TotalFee)); } }
        public int MonthlyFee { get => _monthlyFee; set { _monthlyFee = value; OnPropertyChanged(nameof(MonthlyFee)); } }
        public int LostCardFee { get => _lostCardFee; set { _lostCardFee = value; OnPropertyChanged(nameof(LostCardFee)); } }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public Action? CloseAction { get; set; }
        public bool? DialogResult { get; set; }

        public DateTime? StartDate
        {
            get => DateTime.TryParse(Card.StartDate, out var dt) ? dt : (DateTime?)null;
            set { Card.StartDate = value?.ToString("yyyy-MM-dd"); OnPropertyChanged(nameof(StartDate)); UpdateFee(); }
        }
        public DateTime? ExpiryDate
        {
            get => DateTime.TryParse(Card.ExpiryDate, out var dt) ? dt : (DateTime?)null;
            set { Card.ExpiryDate = value?.ToString("yyyy-MM-dd"); OnPropertyChanged(nameof(ExpiryDate)); UpdateFee(); }
        }

        public AddEditRFIDCardDialogViewModel(RFIDCardModel? card = null, bool isLostCardReissue = false)
        {
            Card = card != null ? card.Clone() : new RFIDCardModel { CardType = "Daily", IsActive = true };
            IsLostCardReissue = isLostCardReissue;

            if (card != null && card.AssignedLicensePlate != null)
                AssignedLicensePlate = card.AssignedLicensePlate;

            SaveCommand = new RelayCommand(async _ => await SaveAsync());
            CancelCommand = new RelayCommand(_ => Cancel());

            UpdateFee();
            UpdateVehicleInfo();
        }

        public bool IsMonthlyCard => Card.CardType == "Monthly";

        private async void UpdateVehicleInfo()
        {
            if (Card.CardType != "Monthly" || string.IsNullOrWhiteSpace(AssignedLicensePlate))
            {
                VehicleOwnerName = "";
                VehicleTypeName = "";
                VehicleIdentityNumber = "";
                IsVehicleValid = false;
                return;
            }

            var vehicleRepo = new VehicleRepository();
            var vehicle = await vehicleRepo.GetByLicensePlateAsync(AssignedLicensePlate.Trim());
            if (vehicle == null)
            {
                VehicleOwnerName = "";
                VehicleTypeName = "";
                VehicleIdentityNumber = "";
                IsVehicleValid = false;
                return;
            }

            // Lấy tên loại xe
            var typeRepo = new VehicleTypeRepository();
            var vtype = await typeRepo.GetByIdAsync(vehicle.VehicleTypeId);

            var rfidRepo = new RFIDCardRepository();
            var allCards = await rfidRepo.GetAllAsync();
            var existsCard = allCards.FirstOrDefault(c =>
                c.CardType == "Monthly" && c.IsActive
                && c.AssignedToVehicleId == vehicle.Id
            );
            if (existsCard != null && !IsLostCardReissue)
            {
                IsVehicleValid = false;
                VehicleOwnerName = vehicle.OwnerName;
                VehicleTypeName = vtype?.TypeName ?? vehicle.VehicleTypeId.ToString();
                VehicleIdentityNumber = vehicle.IdentityNumber;
                return;
            }

            VehicleOwnerName = vehicle.OwnerName;
            VehicleTypeName = vtype?.TypeName ?? vehicle.VehicleTypeId.ToString();
            VehicleIdentityNumber = vehicle.IdentityNumber;
            IsVehicleValid = true;
        }

        private async Task SaveAsync()
        {
            if (Card.CardType == "Monthly")
            {
                if (string.IsNullOrWhiteSpace(AssignedLicensePlate))
                {
                    MessageBox.Show("Phải nhập biển số xe cho thẻ tháng!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var vehicleRepo = new VehicleRepository();
                var vehicle = await vehicleRepo.GetByLicensePlateAsync(AssignedLicensePlate.Trim());
                if (vehicle == null)
                {
                    MessageBox.Show("Không tìm thấy xe trong hệ thống!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var rfidRepo = new RFIDCardRepository();
                var allCards = await rfidRepo.GetAllAsync();
                var existsCard = allCards.FirstOrDefault(c =>
                    c.CardType == "Monthly" && c.IsActive
                    && c.AssignedToVehicleId == vehicle.Id
                );
                if (existsCard != null && !IsLostCardReissue)
                {
                    MessageBox.Show("Xe này đã có thẻ tháng đang hoạt động!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Card.AssignedToVehicleId = vehicle.Id;
                Card.AssignedLicensePlate = vehicle.LicensePlate;

                if (!StartDate.HasValue || !ExpiryDate.HasValue)
                {
                    MessageBox.Show("Phải nhập ngày hiệu lực và ngày hết hạn!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (ExpiryDate <= StartDate)
                {
                    MessageBox.Show("Ngày hết hạn phải lớn hơn ngày hiệu lực!", "Lỗi ngày", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }
            else // Daily
            {
                Card.AssignedToVehicleId = null;
                Card.AssignedLicensePlate = null;
                Card.StartDate = null;
                Card.ExpiryDate = null;
            }

            if (string.IsNullOrWhiteSpace(Card.CardCode))
            {
                MessageBox.Show("Vui lòng nhập mã thẻ!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var repo = new RFIDCardRepository();
            var exists = await repo.GetByCardCodeAsync(Card.CardCode);
            if (exists != null)
            {
                MessageBox.Show("Mã thẻ đã tồn tại, hãy chọn mã khác!", "Trùng mã thẻ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Ghi PaymentLog nếu là Monthly
            if (Card.CardType == "Monthly")
            {
                var feeRepo = new ParkingFeeRepository();
                var vehicleRepo = new VehicleRepository();
                var vehicle = await vehicleRepo.GetByLicensePlateAsync(AssignedLicensePlate.Trim());
                var fee = await feeRepo.GetLatestByVehicleTypeIdAsync(vehicle?.VehicleTypeId ?? 1);

                int createFee = 0, lostFee = 0, totalFee = 0;
                int months = 1;
                if (!IsLostCardReissue)
                {
                    months = ((ExpiryDate.Value.Year - StartDate.Value.Year) * 12) + (ExpiryDate.Value.Month - StartDate.Value.Month) + 1;
                    if (months <= 0) months = 1;
                    createFee = fee?.MonthlyCardFee * months ?? 0;
                }
                lostFee = IsLostCardReissue ? fee?.LostCardFee ?? 0 : 0;
                totalFee = createFee + lostFee;

                await new PaymentLogRepository().InsertAsync(new PaymentLogModel
                {
                    LogTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Username = CurrentUser.Username,
                    CardId = Card.Id,
                    VehicleId = Card.AssignedToVehicleId,
                    FeeType = IsLostCardReissue ? "Cấp lại thẻ tháng (mất thẻ)" : "Tạo mới thẻ tháng",
                    Amount = totalFee,
                    Note = IsLostCardReissue ?
                        $"Phí mất thẻ: {lostFee:N0}" :
                        $"Từ {StartDate:yyyy-MM-dd} đến {ExpiryDate:yyyy-MM-dd} (Phí tạo: {createFee:N0})"
                });
            }

            DialogResult = true;
            CloseAction?.Invoke();
        }

        public async void UpdateFee()
        {
            if (Card.CardType != "Monthly" || !StartDate.HasValue || !ExpiryDate.HasValue)
            {
                TotalFee = 0; MonthlyFee = 0; LostCardFee = 0; return;
            }
            var vehicleRepo = new VehicleRepository();
            var vehicle = await vehicleRepo.GetByLicensePlateAsync(AssignedLicensePlate ?? "");
            int vehicleTypeId = vehicle?.VehicleTypeId ?? 1;
            var feeRepo = new ParkingFeeRepository();
            var fee = await feeRepo.GetLatestByVehicleTypeIdAsync(vehicleTypeId);
            if (fee == null) { TotalFee = 0; MonthlyFee = 0; LostCardFee = 0; return; }

            int months = ((ExpiryDate.Value.Year - StartDate.Value.Year) * 12) + (ExpiryDate.Value.Month - StartDate.Value.Month) + 1;
            if (months <= 0) months = 1;
            MonthlyFee = IsLostCardReissue ? 0 : fee.MonthlyCardFee * months;
            LostCardFee = IsLostCardReissue ? fee.LostCardFee : 0;
            TotalFee = MonthlyFee + LostCardFee;
        }

        private void Cancel()
        {
            DialogResult = false;
            CloseAction?.Invoke();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string propName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
    }
}
