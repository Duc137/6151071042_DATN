using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using ParkingSystem.Models;
using ParkingSystem.Services;
using ParkingSystem.Helpers;
using LiveCharts;
using LiveCharts.Wpf;
using System.Windows;
using Microsoft.Win32;
using OfficeOpenXml;
using System.IO;
using System.Globalization;

namespace ParkingSystem.ViewModels
{
    public class ReportViewModel : INotifyPropertyChanged
    {
        private readonly PaymentLogRepository _payRepo = new PaymentLogRepository();
        private readonly EntryExitLogRepository _entryExitRepo = new EntryExitLogRepository();

        public DateTime StartDate { get => _startDate; set { _startDate = value; OnPropertyChanged(nameof(StartDate)); } }
        private DateTime _startDate = DateTime.Today.AddDays(-6);

        public DateTime EndDate { get => _endDate; set { _endDate = value; OnPropertyChanged(nameof(EndDate)); } }
        private DateTime _endDate = DateTime.Today;

        public ICommand FilterCommand { get; }
        public ICommand ExportRevenueExcelCommand { get; }
        public ICommand ExportFeeTypeExcelCommand { get; }

        // Tổng hợp doanh thu
        public ObservableCollection<RevenueSummaryModel> RevenueSummaryList { get; set; } = new();
        public SeriesCollection RevenueSeries { get; set; } = new();
        public AxesCollection RevenueAxisX { get; set; } = new();
        public AxesCollection RevenueAxisY { get; set; } = new();

        // Chi tiết loại phí
        public ObservableCollection<FeeTypeSummaryModel> FeeTypeSummaryList { get; set; } = new();
        public SeriesCollection FeeTypeSeries { get; set; } = new();
        public AxesCollection FeeTypeAxisX { get; set; } = new();
        public AxesCollection FeeTypeAxisY { get; set; } = new();

        public ReportViewModel()
        {
            FilterCommand = new RelayCommand(async _ => await LoadAllAsync());
            ExportRevenueExcelCommand = new RelayCommand(_ => ExportRevenueExcel());
            ExportFeeTypeExcelCommand = new RelayCommand(_ => ExportFeeTypeExcel());
            InitCharts();
            _ = LoadAllAsync();
        }

        private void InitCharts()
        {
            RevenueAxisX.Clear(); RevenueAxisY.Clear();
            RevenueAxisX.Add(new Axis { Title = "Ngày", Labels = new string[0] });
            RevenueAxisY.Add(new Axis { Title = "VNĐ", LabelFormatter = v => v.ToString("N0") });

            FeeTypeAxisX.Clear(); FeeTypeAxisY.Clear();
            FeeTypeAxisX.Add(new Axis { Title = "Loại phí", Labels = new string[0] });
            FeeTypeAxisY.Add(new Axis { Title = "VNĐ", LabelFormatter = v => v.ToString("N0") });
        }

        // =========================
        // Parse time an toàn (ít tác động, chống fail culture)
        // =========================
        private bool TryParseLogTime(string s, out DateTime t)
        {
            t = default;

            if (string.IsNullOrWhiteSpace(s)) return false;

            // Ưu tiên format bạn hay lưu
            string[] formats =
            {
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-ddTHH:mm:ss",
                "yyyy-MM-dd HH:mm:ss.fff",
                "yyyy-MM-ddTHH:mm:ss.fff",
                "dd/MM/yyyy HH:mm:ss",
                "dd/MM/yyyy H:mm:ss",
                "MM/dd/yyyy HH:mm:ss"
            };

            return DateTime.TryParseExact(
                       s.Trim(),
                       formats,
                       CultureInfo.InvariantCulture,
                       DateTimeStyles.None,
                       out t
                   )
                   || DateTime.TryParse(s, out t);
        }

        public async Task LoadAllAsync()
        {
            // ===== 1) Load logs =====
            var allPay = (await _payRepo.GetAllAsync()).ToList();
            var allEntryExit = (await _entryExitRepo.GetAllAsync()).ToList();

            // ===== 2) Filter theo ngày (PaymentLog) =====
            var payLogs = allPay
                .Select(l =>
                {
                    if (!TryParseLogTime(l.LogTime, out var tt)) return null;
                    return new { Log = l, Time = tt };
                })
                .Where(x => x != null && x.Time.Date >= StartDate.Date && x.Time.Date <= EndDate.Date)
                // Nếu sau này bạn có ghi "Phí gửi xe" vào PaymentLogs thì tránh bị cộng 2 lần
                .Where(x => !string.Equals(x.Log.FeeType?.Trim(), "Phí gửi xe", StringComparison.OrdinalIgnoreCase))
                .Select(x => x!)
                .ToList();

            // ===== 3) Filter theo ngày (EntryExitLog: phí gửi xe thực tế) =====
            var entryExitFeeLogs = allEntryExit
                .Select(l =>
                {
                    if (string.IsNullOrWhiteSpace(l.ExitTime)) return null;
                    if (!TryParseLogTime(l.ExitTime, out var tt)) return null;
                    if (l.FeeCharged <= 0) return null;
                    return new { Log = l, Time = tt };
                })
                .Where(x => x != null && x.Time.Date >= StartDate.Date && x.Time.Date <= EndDate.Date)
                .Select(x => x!)
                .ToList();

            // ===== 4) Tổng hợp doanh thu theo ngày: PaymentLogs + EntryExitLogs =====
            RevenueSummaryList.Clear();

            for (var date = StartDate.Date; date <= EndDate.Date; date = date.AddDays(1))
            {
                var payInDay = payLogs.Where(x => x.Time.Date == date);
                var parkInDay = entryExitFeeLogs.Where(x => x.Time.Date == date);

                int revenuePay = payInDay.Sum(x => x.Log.Amount);
                int revenuePark = parkInDay.Sum(x => x.Log.FeeCharged);

                int countPay = payInDay.Count();
                int countPark = parkInDay.Count();

                RevenueSummaryList.Add(new RevenueSummaryModel
                {
                    Date = date,
                    Revenue = revenuePay + revenuePark,
                    TransactionCount = countPay + countPark
                });
            }

            // ===== 5) Chart doanh thu =====
            RevenueSeries.Clear();
            RevenueSeries.Add(new ColumnSeries
            {
                Title = "Doanh thu (VNĐ)",
                Values = new ChartValues<double>(RevenueSummaryList.Select(x => (double)x.Revenue))
            });
            RevenueAxisX[0].Labels = RevenueSummaryList.Select(x => x.Date.ToString("dd/MM")).ToArray();

            // ===== 6) Chi tiết loại phí (giữ logic cũ để ít tác động) =====
            FeeTypeSummaryList.Clear();

            // Group các loại phí từ PaymentLog
            var feeTypeGroups = payLogs
                .GroupBy(x => x.Log.FeeType)
                .Select(g => new FeeTypeSummaryModel
                {
                    FeeType = g.Key,
                    TransactionCount = g.Count(),
                    TotalAmount = g.Sum(x => x.Log.Amount)
                })
                .ToList();

            // Thêm "Phí gửi xe" (EntryExitLog)
            if (entryExitFeeLogs.Any())
            {
                FeeTypeSummaryList.Add(new FeeTypeSummaryModel
                {
                    FeeType = "Phí gửi xe",
                    TransactionCount = entryExitFeeLogs.Count(),
                    TotalAmount = entryExitFeeLogs.Sum(x => x.Log.FeeCharged)
                });
            }

            foreach (var f in feeTypeGroups)
                FeeTypeSummaryList.Add(f);

            // Biểu đồ loại phí
            FeeTypeSeries.Clear();
            FeeTypeSeries.Add(new ColumnSeries
            {
                Title = "Tổng tiền",
                Values = new ChartValues<double>(FeeTypeSummaryList.Select(x => (double)x.TotalAmount))
            });
            FeeTypeAxisX[0].Labels = FeeTypeSummaryList.Select(x => x.FeeType).ToArray();

            // Notify UI
            OnPropertyChanged(nameof(RevenueSeries));
            OnPropertyChanged(nameof(RevenueAxisX));
            OnPropertyChanged(nameof(RevenueAxisY));
            OnPropertyChanged(nameof(FeeTypeSeries));
            OnPropertyChanged(nameof(FeeTypeAxisX));
            OnPropertyChanged(nameof(FeeTypeAxisY));
        }

        private void ExportRevenueExcel()
        {
            try
            {
                SaveFileDialog dlg = new SaveFileDialog { Filter = "Excel files (*.xlsx)|*.xlsx", FileName = $"BaoCao_DoanhThu_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx" };
                if (dlg.ShowDialog() != true) return;

                OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
                using (var p = new ExcelPackage())
                {
                    var ws = p.Workbook.Worksheets.Add("DoanhThu");
                    ws.Cells[1, 1].Value = "Ngày";
                    ws.Cells[1, 2].Value = "Doanh thu (VNĐ)";
                    ws.Cells[1, 3].Value = "Số giao dịch";
                    int row = 2;
                    foreach (var item in RevenueSummaryList)
                    {
                        ws.Cells[row, 1].Value = item.Date.ToString("yyyy-MM-dd");
                        ws.Cells[row, 2].Value = item.Revenue;
                        ws.Cells[row, 3].Value = item.TransactionCount;
                        row++;
                    }
                    ws.Cells[ws.Dimension.Address].AutoFitColumns();
                    p.SaveAs(new FileInfo(dlg.FileName));
                }
                MessageBox.Show("Xuất Excel thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi xuất Excel: " + ex.Message);
            }
        }

        private void ExportFeeTypeExcel()
        {
            try
            {
                SaveFileDialog dlg = new SaveFileDialog { Filter = "Excel files (*.xlsx)|*.xlsx", FileName = $"BaoCao_LoaiPhi_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx" };
                if (dlg.ShowDialog() != true) return;

                OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
                using (var p = new ExcelPackage())
                {
                    var ws = p.Workbook.Worksheets.Add("LoaiPhi");
                    ws.Cells[1, 1].Value = "Loại phí";
                    ws.Cells[1, 2].Value = "Số giao dịch";
                    ws.Cells[1, 3].Value = "Tổng tiền (VNĐ)";
                    int row = 2;
                    foreach (var item in FeeTypeSummaryList)
                    {
                        ws.Cells[row, 1].Value = item.FeeType;
                        ws.Cells[row, 2].Value = item.TransactionCount;
                        ws.Cells[row, 3].Value = item.TotalAmount;
                        row++;
                    }
                    ws.Cells[ws.Dimension.Address].AutoFitColumns();
                    p.SaveAs(new FileInfo(dlg.FileName));
                }
                MessageBox.Show("Xuất Excel thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi xuất Excel: " + ex.Message);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // Models
        public class RevenueSummaryModel
        {
            public DateTime Date { get; set; }
            public int Revenue { get; set; }
            public int TransactionCount { get; set; }
        }

        public class FeeTypeSummaryModel
        {
            public string FeeType { get; set; } = "";
            public int TransactionCount { get; set; }
            public int TotalAmount { get; set; }
        }
    }
}
