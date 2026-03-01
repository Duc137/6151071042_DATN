using System;
using System.ComponentModel;
using System.Data.SQLite;
using Dapper;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Threading;
using LiveCharts;
using LiveCharts.Wpf;

namespace ParkingSystem.ViewModels
{
    public class DashboardViewModel : INotifyPropertyChanged
    {
        private readonly string _connStr = @"Data Source=D:\DATN\ParkingSystem\Resources\parking.db;Version=3;";

        public int EntryCountToday { get => _entryCountToday; set { _entryCountToday = value; OnPropertyChanged(nameof(EntryCountToday)); } }
        private int _entryCountToday;

        public int ExitCountToday { get => _exitCountToday; set { _exitCountToday = value; OnPropertyChanged(nameof(ExitCountToday)); } }
        private int _exitCountToday;

        public int VehiclesInParking { get => _vehiclesInParking; set { _vehiclesInParking = value; OnPropertyChanged(nameof(VehiclesInParking)); } }
        private int _vehiclesInParking;

        public int RevenueToday { get => _revenueToday; set { _revenueToday = value; OnPropertyChanged(nameof(RevenueToday)); } }
        private int _revenueToday;

        public int MonthlyCardExpiredCount { get => _monthlyCardExpiredCount; set { _monthlyCardExpiredCount = value; OnPropertyChanged(nameof(MonthlyCardExpiredCount)); } }
        private int _monthlyCardExpiredCount;

        // LiveCharts: Chart Data
        public SeriesCollection RevenueSeries { get; set; }
        public string[] RevenueLabels { get; set; }
        public SeriesCollection EntryExitSeries { get; set; }
        public string[] EntryExitLabels { get; set; }

        private DispatcherTimer _timer;

        public DashboardViewModel()
        {
            RevenueSeries = new SeriesCollection();
            EntryExitSeries = new SeriesCollection();
            RevenueLabels = new string[0];
            EntryExitLabels = new string[0];

            LoadDataAsync();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(30);
            _timer.Tick += async (s, e) => await LoadDataAsync();
            _timer.Start();
        }

        public async Task LoadDataAsync()
        {
            var today = DateTime.Today.ToString("yyyy-MM-dd");

            using var conn = new SQLiteConnection(_connStr);

            _entryCountToday = await conn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(1) FROM EntryExitLogs WHERE EntryTime >= @today AND EntryTime < date(@today, '+1 day')",
                new { today });

            _exitCountToday = await conn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(1) FROM EntryExitLogs WHERE ExitTime >= @today AND ExitTime < date(@today, '+1 day')",
                new { today });

            _vehiclesInParking = await conn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(1) FROM EntryExitLogs WHERE ExitTime IS NULL");

            _revenueToday = await conn.ExecuteScalarAsync<int>(
                @"SELECT IFNULL(SUM(FeeCharged), 0) FROM EntryExitLogs 
                  WHERE ExitTime >= @today AND ExitTime < date(@today, '+1 day')",
                new { today });

            _monthlyCardExpiredCount = await conn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(1) FROM RFIDCards 
                  WHERE CardType = 'Monthly' 
                  AND ExpiryDate IS NOT NULL
                  AND date(ExpiryDate) < date('now')");

            OnPropertyChanged(nameof(EntryCountToday));
            OnPropertyChanged(nameof(ExitCountToday));
            OnPropertyChanged(nameof(VehiclesInParking));
            OnPropertyChanged(nameof(RevenueToday));
            OnPropertyChanged(nameof(MonthlyCardExpiredCount));

            await LoadRevenueChartAsync();
            await LoadEntryExitChartAsync();
        }

        private async Task LoadRevenueChartAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            var today = DateTime.Today;
            var revenues = new ChartValues<int>();
            var labels = new string[7];

            for (int i = 6; i >= 0; i--)
            {
                var day = today.AddDays(-i).ToString("yyyy-MM-dd");
                var sum = await conn.ExecuteScalarAsync<int>(
                    "SELECT IFNULL(SUM(FeeCharged), 0) FROM EntryExitLogs WHERE ExitTime >= @day AND ExitTime < date(@day, '+1 day')",
                    new { day });
                revenues.Add(sum);
                labels[6 - i] = today.AddDays(-i).ToString("dd/MM");
            }

            RevenueSeries.Clear();
            RevenueSeries.Add(new ColumnSeries
            {
                Title = "Doanh thu (VNĐ)",
                Values = revenues
            });
            RevenueLabels = labels;
            OnPropertyChanged(nameof(RevenueSeries));
            OnPropertyChanged(nameof(RevenueLabels));
        }

        private async Task LoadEntryExitChartAsync()
        {
            using var conn = new SQLiteConnection(_connStr);
            var today = DateTime.Today;

            var entryValues = new ChartValues<int>();
            var exitValues = new ChartValues<int>();
            var labels = new string[7];

            for (int i = 6; i >= 0; i--)
            {
                var day = today.AddDays(-i).ToString("yyyy-MM-dd");
                var entry = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM EntryExitLogs WHERE EntryTime >= @day AND EntryTime < date(@day, '+1 day')",
                    new { day });
                var exit = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM EntryExitLogs WHERE ExitTime >= @day AND ExitTime < date(@day, '+1 day')",
                    new { day });

                entryValues.Add(entry);
                exitValues.Add(exit);
                labels[6 - i] = today.AddDays(-i).ToString("dd/MM");
            }

            EntryExitSeries.Clear();
            EntryExitSeries.Add(new LineSeries
            {
                Title = "Lượt vào",
                Values = entryValues,
                PointGeometry = DefaultGeometries.Circle,
                StrokeThickness = 2
            });
            EntryExitSeries.Add(new LineSeries
            {
                Title = "Lượt ra",
                Values = exitValues,
                PointGeometry = DefaultGeometries.Triangle,
                StrokeThickness = 2
            });
            EntryExitLabels = labels;
            OnPropertyChanged(nameof(EntryExitSeries));
            OnPropertyChanged(nameof(EntryExitLabels));
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
