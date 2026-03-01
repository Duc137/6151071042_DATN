using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Helpers;
using ParkingSystem.Models;

namespace ParkingSystem.ViewModels
{
    public class LostDailyCardDialogViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<EntryExitLogModel> Logs { get; set; } = new ObservableCollection<EntryExitLogModel>();
        public ObservableCollection<EntryExitLogModel> FilteredLogs { get; set; } = new ObservableCollection<EntryExitLogModel>();
        private EntryExitLogModel _selectedLog;
        public EntryExitLogModel SelectedLog
        {
            get => _selectedLog;
            set { _selectedLog = value; OnPropertyChanged(nameof(SelectedLog)); OnPropertyChanged(nameof(InfoText)); }
        }
        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(nameof(SearchText)); FilterLogs(); }
        }

        public ICommand ViewImageCommand { get; }

        public string InfoText => SelectedLog == null ? "" : $"Biển số: {SelectedLog.EntryPlate} | Vào lúc: {SelectedLog.EntryTime}";

        public Action CloseAction { get; set; }

        public LostDailyCardDialogViewModel()
        {
            ViewImageCommand = new RelayCommand(ShowImage);
        }

        public void LoadLogs(System.Collections.Generic.IEnumerable<EntryExitLogModel> logs)
        {
            Logs.Clear();
            foreach (var log in logs) Logs.Add(log);
            FilterLogs();
        }

        private void FilterLogs()
        {
            FilteredLogs.Clear();
            var search = (SearchText ?? "").Trim();
            var query = string.IsNullOrWhiteSpace(search)
                ? Logs
                : Logs.Where(l =>
                    (l.EntryPlate ?? "").Contains(search, StringComparison.InvariantCultureIgnoreCase) ||
                    (l.EntryTime ?? "").Contains(search, StringComparison.InvariantCultureIgnoreCase));
            foreach (var log in query) FilteredLogs.Add(log);
            if (!FilteredLogs.Contains(SelectedLog))
                SelectedLog = FilteredLogs.FirstOrDefault();
        }


        private void ShowImage(object obj)
        {
            if (obj is EntryExitLogModel log && !string.IsNullOrEmpty(log.CameraSnapshotPath) && File.Exists(log.CameraSnapshotPath))
            {
                // Hiện dialog ảnh đơn giản
                var win = new Window
                {
                    Title = $"Ảnh vào - {log.EntryPlate}",
                    Width = 500,
                    Height = 320,
                    Content = new System.Windows.Controls.Image
                    {
                        Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(log.CameraSnapshotPath)),
                        Stretch = System.Windows.Media.Stretch.Uniform
                    },
                    WindowStartupLocation = WindowStartupLocation.CenterScreen
                };
                win.ShowDialog();
            }
            else
            {
                MessageBox.Show("Không tìm thấy ảnh!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
