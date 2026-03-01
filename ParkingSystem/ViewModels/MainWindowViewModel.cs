using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Helpers;
using ParkingSystem.Models;
using ParkingSystem.Views;

namespace ParkingSystem.ViewModels
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private object _currentView;
        public object CurrentView
        {
            get => _currentView;
            set { _currentView = value; OnPropertyChanged(nameof(CurrentView)); }
        }
        public UserModel CurrentUser { get; set; }
        public ICommand ShowDashboardCommand { get; }
        public ICommand ShowRFIDCardCommand { get; }
        public ICommand ShowVehicleCommand { get; }
        public ICommand ShowSystemLogCommand { get; }
        public ICommand ShowEntryExitLogCommand { get; }
        public ICommand ShowReportCommand { get; }
        public ICommand ShowUserCommand { get; }
        public ICommand ShowParkingFeeCommand { get; }
        public ICommand ChangePasswordCommand { get; }
        public ICommand LogoutCommand { get; }

        public MainWindowViewModel(UserModel user)
        {
            CurrentUser = user;
            ShowDashboardCommand = new RelayCommand(_ => CurrentView = new DashboardView());
            ShowRFIDCardCommand = new RelayCommand(_ => CurrentView = new RFIDCardManagementView());
            ShowVehicleCommand = new RelayCommand(_ => CurrentView = new VehicleManagementView());
            ShowSystemLogCommand = new RelayCommand(_ => CurrentView = new SystemLogView());
            ShowEntryExitLogCommand = new RelayCommand(_ => CurrentView = new EntryExitLogView());
            ShowReportCommand = new RelayCommand(_ => CurrentView = new ReportView());
            ShowUserCommand = new RelayCommand(_ => CurrentView = new UserManagementView());
            ShowParkingFeeCommand = new RelayCommand(_ => CurrentView = new ParkingFeeManagementView());
            LogoutCommand = new RelayCommand(_ => Logout());
            ChangePasswordCommand = new RelayCommand(_ => ChangePassword());

            CurrentView = new DashboardView();
        }

        private void Logout()
        {
            var login = new LoginWindow();
            login.Show();
            // Đóng MainWindow hiện tại
            Application.Current.Windows
                .OfType<Window>()
                .FirstOrDefault(w => w is MainWindow)
                ?.Close();
        }

        private void ChangePassword()
        {
            var dlg = new ParkingSystem.Views.Dialogs.ChangePasswordDialog(CurrentUser);
            dlg.ShowDialog();
        }
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

    }
}
