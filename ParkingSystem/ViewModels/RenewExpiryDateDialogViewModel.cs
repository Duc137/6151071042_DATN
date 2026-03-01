using ParkingSystem.Helpers;
using System;
using System.ComponentModel;
using System.Windows.Input;

namespace ParkingSystem.ViewModels
{
    public class RenewExpiryDateDialogViewModel : INotifyPropertyChanged
    {
        public DateTime OldExpiryDate { get; set; }
        public DateTime? NewExpiryDate { get; set; }

        private int _monthsToRenew = 1;
        public int MonthsToRenew
        {
            get => _monthsToRenew;
            set
            {
                _monthsToRenew = value < 0 ? 0 : value;
                OnPropertyChanged(nameof(MonthsToRenew));
                UpdateExpiryAndFee();
            }
        }

        private int _yearsToRenew = 0;
        public int YearsToRenew
        {
            get => _yearsToRenew;
            set
            {
                _yearsToRenew = value < 0 ? 0 : value;
                OnPropertyChanged(nameof(YearsToRenew));
                UpdateExpiryAndFee();
            }
        }

        private bool _isEndOfMonth = true;
        public bool IsEndOfMonth
        {
            get => _isEndOfMonth;
            set
            {
                if (_isEndOfMonth != value)
                {
                    _isEndOfMonth = value;
                    if (value) IsEndOfYear = false;
                    UpdateExpiryAndFee();
                }
            }
        }

        private bool _isEndOfYear = false;
        public bool IsEndOfYear
        {
            get => _isEndOfYear;
            set
            {
                if (_isEndOfYear != value)
                {
                    _isEndOfYear = value;
                    if (value) IsEndOfMonth = false;
                    UpdateExpiryAndFee();
                }
            }
        }

        public int RenewalFee { get; set; }
        public int LateFee { get; set; }
        public int TotalFee { get; set; }

        public ICommand SaveCommand { get; set; }
        public ICommand CancelCommand { get; set; }
        public Action<bool>? CloseAction { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        // Các thuộc tính truyền vào từ ngoài (Card, Fee,...)
        public int MonthlyCardRenewalFee { get; set; }
        public int DailyFee { get; set; }
        public DateTime CardExpiryDate { get; set; }

        public RenewExpiryDateDialogViewModel(DateTime expiry, int monthlyRenewalFee, int dailyFee)
        {
            OldExpiryDate = expiry;
            CardExpiryDate = expiry;
            MonthlyCardRenewalFee = monthlyRenewalFee;
            DailyFee = dailyFee;

            MonthsToRenew = 1;
            YearsToRenew = 0;
            IsEndOfMonth = true;
            IsEndOfYear = false;
            UpdateExpiryAndFee();

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        private void UpdateExpiryAndFee()
        {
            // Tính ngày hết hạn mới dựa trên lựa chọn
            DateTime start = CardExpiryDate > DateTime.Today ? CardExpiryDate : DateTime.Today;
            int months = MonthsToRenew + YearsToRenew * 12;
            if (months <= 0) months = 1;
            DateTime rawExpiry = start.AddMonths(months);

            if (IsEndOfMonth)
            {
                // Đặt ngày hết hạn là ngày cuối tháng của tháng đó
                NewExpiryDate = new DateTime(rawExpiry.Year, rawExpiry.Month, DateTime.DaysInMonth(rawExpiry.Year, rawExpiry.Month));
            }
            else if (IsEndOfYear)
            {
                // Đặt ngày hết hạn là ngày cuối năm
                NewExpiryDate = new DateTime(rawExpiry.Year, 12, 31);
            }
            else
            {
                NewExpiryDate = rawExpiry;
            }

            RenewalFee = MonthlyCardRenewalFee * months;

            // Nếu thẻ đã hết hạn → tính phí trễ
            LateFee = 0;
            if (CardExpiryDate < DateTime.Today)
            {
                int lateDays = (DateTime.Today - CardExpiryDate).Days;
                LateFee = lateDays * DailyFee;
            }

            TotalFee = RenewalFee + LateFee;
            OnPropertyChanged(nameof(NewExpiryDate));
            OnPropertyChanged(nameof(RenewalFee));
            OnPropertyChanged(nameof(LateFee));
            OnPropertyChanged(nameof(TotalFee));
        }

        private void Save()
        {
            if (NewExpiryDate == null || NewExpiryDate < DateTime.Today)
            {
                System.Windows.MessageBox.Show("Ngày hết hạn phải lớn hơn hoặc bằng hôm nay!", "Lỗi", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }
            CloseAction?.Invoke(true);
        }

        private void Cancel()
        {
            CloseAction?.Invoke(false);
        }

        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
