using OfficeOpenXml; // EPPlus
using ParkingSystem.Models;
using ParkingSystem.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace ParkingSystem.Views.Dialogs
{
    public partial class LogSearchDialog : Window
    {
        private EntryExitLogRepository _repo = new EntryExitLogRepository();
        private List<EntryExitLogModel> _allLogs = new List<EntryExitLogModel>();

        public LogSearchDialog()
        {
            InitializeComponent();
            LoadLogs();
        }

        private async void LoadLogs()
        {
            // Mặc định: chọn hôm nay và tick "Chỉ hôm nay"
            dpDate.SelectedDate = DateTime.Today;
            cbOnlyToday.IsChecked = true;

            await ApplyFilterAsync();
        }

        private async void BtnFilter_Click(object sender, RoutedEventArgs e)
        {
            await ApplyFilterAsync();
        }

        private async System.Threading.Tasks.Task ApplyFilterAsync()
        {
            try
            {
                string searchText = tbSearch.Text.Trim().ToLower();

                // Nếu tick "Chỉ hôm nay" thì lấy ngày từ DatePicker (mặc định Today)
                // Nếu không tick thì bỏ lọc ngày (tất cả)
                bool onlyToday = cbOnlyToday.IsChecked == true;

                string day = "";
                if (onlyToday)
                {
                    var d = dpDate.SelectedDate ?? DateTime.Today;
                    dpDate.SelectedDate = d;
                    day = d.ToString("yyyy-MM-dd");
                }

                bool onlyInParking = cbInParking.IsChecked == true;

                // Lấy toàn bộ trước (Mức 1: lọc trên UI)
                IEnumerable<EntryExitLogModel> logs = await _repo.GetAllAsync();

                // 1) Lọc theo ngày (chỉ khi tick "Chỉ hôm nay")
                if (onlyToday && !string.IsNullOrEmpty(day))
                {
                    logs = logs.Where(l =>
                        (l.EntryTime != null && l.EntryTime.StartsWith(day)) ||
                        (l.ExitTime != null && l.ExitTime.StartsWith(day)));
                }

                // 2) Lọc xe đang gửi
                if (onlyInParking)
                {
                    logs = logs.Where(l => string.IsNullOrWhiteSpace(l.ExitTime));
                }

                // 3) Lọc theo text search
                if (!string.IsNullOrEmpty(searchText))
                {
                    logs = logs.Where(l =>
                        (l.EntryPlate != null && l.EntryPlate.ToLower().Contains(searchText)) ||
                        (l.ExitPlate != null && l.ExitPlate.ToLower().Contains(searchText)) ||
                        (l.CardId.ToString().Contains(searchText))
                    );
                }

                _allLogs = logs
                    .OrderByDescending(l => l.EntryTime)
                    .ToList();

                dgLogs.ItemsSource = _allLogs;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi lọc dữ liệu: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (_allLogs.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName = "EntryExitLogs.xlsx",
                Filter = "Excel files (*.xlsx)|*.xlsx"
            };

            if (dlg.ShowDialog() == true)
            {
                using (var p = new ExcelPackage())
                {
                    var ws = p.Workbook.Worksheets.Add("Logs");

                    ws.Cells[1, 1].Value = "ID";
                    ws.Cells[1, 2].Value = "CardId";
                    ws.Cells[1, 3].Value = "Biển số vào";
                    ws.Cells[1, 4].Value = "Biển số ra";
                    ws.Cells[1, 5].Value = "Thời gian vào";
                    ws.Cells[1, 6].Value = "Thời gian ra";
                    ws.Cells[1, 7].Value = "Phí";
                    ws.Cells[1, 8].Value = "Qua đêm";

                    for (int i = 0; i < _allLogs.Count; i++)
                    {
                        var l = _allLogs[i];
                        ws.Cells[i + 2, 1].Value = l.Id;
                        ws.Cells[i + 2, 2].Value = l.CardId;
                        ws.Cells[i + 2, 3].Value = l.EntryPlate;
                        ws.Cells[i + 2, 4].Value = l.ExitPlate;
                        ws.Cells[i + 2, 5].Value = l.EntryTime;
                        ws.Cells[i + 2, 6].Value = l.ExitTime;
                        ws.Cells[i + 2, 7].Value = l.FeeCharged;
                        ws.Cells[i + 2, 8].Value = l.IsOvernight ? "Có" : "";
                    }

                    ws.Cells.AutoFitColumns();
                    File.WriteAllBytes(dlg.FileName, p.GetAsByteArray());
                }

                MessageBox.Show("Đã xuất file Excel!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
