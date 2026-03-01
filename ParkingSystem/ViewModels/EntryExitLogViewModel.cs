using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Models;
using ParkingSystem.Services;
using System.Windows.Controls;
using Microsoft.Win32;
using OfficeOpenXml;
using System.IO;
using ParkingSystem.Helpers;//nuget: EPPlus

namespace ParkingSystem.ViewModels
{
    public class EntryExitLogViewModel : INotifyPropertyChanged
    {
        private readonly EntryExitLogRepository _repo = new EntryExitLogRepository();

        public ObservableCollection<EntryExitLogModel> Logs { get; set; } = new ObservableCollection<EntryExitLogModel>();
        private EntryExitLogModel? _selectedLog;
        public EntryExitLogModel? SelectedLog
        {
            get => _selectedLog;
            set { _selectedLog = value; OnPropertyChanged(nameof(SelectedLog)); }
        }
        public DateTime? StartDate { get; set; } = DateTime.Today;
        public string StartTimeStr { get; set; } = "00:00:00";
        public DateTime? EndDate { get; set; } = DateTime.Now.Date;
        public string EndTimeStr { get; set; } = "23:59:59";

        // Hàm lấy ra DateTime hoàn chỉnh
        public DateTime? StartTimeFull
        {
            get
            {
                if (StartDate == null) return null;
                if (TimeSpan.TryParse(StartTimeStr, out var t))
                    return StartDate.Value.Date + t;
                return StartDate.Value.Date;
            }
        }
        public DateTime? EndTimeFull
        {
            get
            {
                if (EndDate == null) return null;
                if (TimeSpan.TryParse(EndTimeStr, out var t))
                    return EndDate.Value.Date + t;
                return EndDate.Value.Date.AddDays(1).AddTicks(-1); // Đến hết ngày
            }
        }

        public string SearchText { get; set; } = "";

        // 2 trường filter thời gian (gợi ý bạn nên binding với DateTimePicker)
        public DateTime? StartTime { get; set; } = DateTime.Today;
        public DateTime? EndTime { get; set; } = DateTime.Now;

        public ICommand SearchCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand DetailCommand { get; }

        public EntryExitLogViewModel()
        {
            SearchCommand = new RelayCommand(async _ => await SearchAsync());
            RefreshCommand = new RelayCommand(async _ => await LoadAllAsync());
            ExportCommand = new RelayCommand(_ => ExportExcel());
            DetailCommand = new RelayCommand(_ => ShowDetail(), _ => SelectedLog != null);

            _ = LoadAllAsync();
        }

        public async Task LoadAllAsync()
        {
            Logs.Clear();
            var logs = await _repo.GetAllAsync();
            foreach (var log in logs.OrderByDescending(l => l.EntryTime))
                Logs.Add(log);
        }

        public async Task SearchAsync()
        {
            Logs.Clear();
            var allLogs = await _repo.GetAllAsync();

            var filtered = allLogs.Where(l =>
            {
                // Filter theo khoảng thời gian (EntryTime hoặc ExitTime trong range)
                DateTime? entry = TryParseDateTime(l.EntryTime);
                DateTime? exit = TryParseDateTime(l.ExitTime);
                bool inRange = false;
                if (StartTimeFull != null && EndTimeFull != null)
                {
                    inRange =
                        (entry != null && entry >= StartTimeFull && entry <= EndTimeFull) ||
                        (exit != null && exit >= StartTimeFull && exit <= EndTimeFull);
                }
                else
                {
                    inRange = true;
                }

                // Filter thêm theo SearchText (biển số/mã thẻ)
                bool match = true;
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    match = (l.EntryPlate != null && l.EntryPlate.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                        || (l.ExitPlate != null && l.ExitPlate.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                        || l.CardId.ToString().Contains(SearchText);
                }
                return inRange && match;
            });

            foreach (var log in filtered.OrderByDescending(l => l.EntryTime))
                Logs.Add(log);
        }

        private DateTime? TryParseDateTime(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            if (DateTime.TryParse(s, out var dt)) return dt;
            return null;
        }

        // Nút chi tiết, show popup
        private void ShowDetail()
        {
            if (SelectedLog == null) return;
            var dlg = new ParkingSystem.Views.Dialogs.EntryExitLogDetailDialog(SelectedLog);
            dlg.ShowDialog();
        }

        // Export Excel (chỉ các log hiện tại trên DataGrid)
        private void ExportExcel()
        {
            try
            {
                SaveFileDialog dlg = new SaveFileDialog
                {
                    Filter = "Excel files (*.xlsx)|*.xlsx",
                    FileName = $"EntryExitLogs_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
                };
                if (dlg.ShowDialog() == true)
                {
                    using (var p = new ExcelPackage())
                    {
                        var ws = p.Workbook.Worksheets.Add("Logs");
                        // Header
                        ws.Cells[1, 1].Value = "ID";
                        ws.Cells[1, 2].Value = "Mã thẻ";
                        ws.Cells[1, 3].Value = "Biển số vào";
                        ws.Cells[1, 4].Value = "Biển số ra";
                        ws.Cells[1, 5].Value = "Thời gian vào";
                        ws.Cells[1, 6].Value = "Thời gian ra";
                        ws.Cells[1, 7].Value = "Phí";
                        ws.Cells[1, 8].Value = "Qua đêm";
                        ws.Cells[1, 9].Value = "Ảnh";

                        int row = 2;
                        foreach (var log in Logs)
                        {
                            ws.Cells[row, 1].Value = log.Id;
                            ws.Cells[row, 2].Value = log.CardId;
                            ws.Cells[row, 3].Value = log.EntryPlate;
                            ws.Cells[row, 4].Value = log.ExitPlate;
                            ws.Cells[row, 5].Value = log.EntryTime;
                            ws.Cells[row, 6].Value = log.ExitTime;
                            ws.Cells[row, 7].Value = log.FeeCharged;
                            ws.Cells[row, 8].Value = log.IsOvernight ? "Có" : "Không";
                            ws.Cells[row, 9].Value = log.CameraSnapshotPath;
                            row++;
                        }
                        ws.Cells.AutoFitColumns();
                        p.SaveAs(new FileInfo(dlg.FileName));
                    }
                    MessageBox.Show("Xuất Excel thành công!", "OK", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Xuất Excel lỗi: " + ex.Message);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
