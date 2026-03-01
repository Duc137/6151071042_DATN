using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;
using ParkingSystem.Models;
using ParkingSystem.Services;
using ParkingSystem.Helpers;

namespace ParkingSystem.ViewModels
{
    public class SystemLogViewModel : INotifyPropertyChanged
    {
        private readonly SystemLogRepository _repo = new SystemLogRepository();
        public ObservableCollection<SystemLogModel> Logs { get; set; } = new ObservableCollection<SystemLogModel>();

        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(nameof(SearchText)); }
        }

        private DateTime? _fromDate;
        public DateTime? FromDate
        {
            get => _fromDate;
            set { _fromDate = value; OnPropertyChanged(nameof(FromDate)); }
        }

        private DateTime? _toDate;
        public DateTime? ToDate
        {
            get => _toDate;
            set { _toDate = value; OnPropertyChanged(nameof(ToDate)); }
        }

        public ICommand SearchCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand ReloadCommand { get; }

        public SystemLogViewModel()
        {
            SearchCommand = new RelayCommand(async _ => await SearchAsync());
            ExportCommand = new RelayCommand(_ => ExportToExcel());
            ReloadCommand = new RelayCommand(async _ => await LoadAllAsync());
            _ = LoadAllAsync();
        }

        public async Task LoadAllAsync()
        {
            Logs.Clear();
            foreach (var log in await _repo.GetAllAsync())
                Logs.Add(log);
        }

        public async Task SearchAsync()
        {
            Logs.Clear();
            var allLogs = await _repo.GetAllAsync();
            foreach (var log in allLogs)
            {
                // Lọc theo từ khóa
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    if (!(log.Username?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) == true ||
                          log.Action?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) == true ||
                          log.Details?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) == true))
                        continue;
                }

                // Lọc theo ngày
                if (FromDate != null && log.LogTime < FromDate.Value.Date) continue;
                if (ToDate != null && log.LogTime > ToDate.Value.Date.AddDays(1).AddTicks(-1)) continue;

                Logs.Add(log);
            }
        }

        private void ExportToExcel()
        {
            // Dùng SaveFileDialog để chọn nơi lưu file csv
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"SystemLog_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                Filter = "CSV Files (*.csv)|*.csv"
            };
            if (dlg.ShowDialog() != true) return;
            var filePath = dlg.FileName;

            using (var sw = new System.IO.StreamWriter(filePath, false, System.Text.Encoding.UTF8))
            {
                // Header
                sw.WriteLine("Thời gian,Người thao tác,Thao tác,Chi tiết");
                foreach (var log in Logs)
                {
                    string line = $"\"{log.LogTime:yyyy-MM-dd HH:mm:ss}\",\"{log.Username}\",\"{log.Action}\",\"{log.Details?.Replace("\"", "'")}\"";
                    sw.WriteLine(line);
                }
            }
            System.Windows.MessageBox.Show("Xuất file log thành công!", "Thành công");
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
