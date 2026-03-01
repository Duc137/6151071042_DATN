using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Services;

namespace ParkingSystem.ViewModels
{
    public class LoginViewModel : INotifyPropertyChanged
    {
        public static string CurrentUsername { get; private set; } = "";

        private string _username = "";
        public string Username
        {
            get => _username;
            set { _username = value; OnPropertyChanged(); }
        }

        public string ErrorMessage { get; set; } = "";

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }

        // Hàm này sẽ được gọi từ code-behind, truyền vào password
        public async void DoLogin(string password)
        {
            ErrorMessage = "";
            var userRepo = new UserRepository();
            var user = await userRepo.AuthenticateAsync(Username, password);
            if (user != null)
            {
                CurrentUsername = Username;
                // Ghi nhận UserId, Username cho các nghiệp vụ khác nếu cần
                ParkingSystem.Helpers.CurrentUser.Username = Username;
                ParkingSystem.Helpers.CurrentUser.UserId = user.Id;

                // Nếu là nhân viên (Staff, RoleId = 2) thì vào EntryExitView
                if (user.RoleId == 2)
                {
                    var entryView = new ParkingSystem.Views.EntryExitView();
                    entryView.DataContext = new ParkingSystem.ViewModels.EntryExitViewModel();
                    var win = new Window
                    {
                        Title = "Giao diện vào/ra bãi xe",
                        Content = entryView,
                        Width = 1100,
                        Height = 800
                    };
                    win.Show();
                }
                else // Còn lại (ví dụ Admin) vào MainWindow
                {
                    var main = new MainWindow(user);
                    main.Show();
                }

                // Đóng cửa sổ login
                Application.Current.Windows
                    .OfType<Window>()
                    .FirstOrDefault(w => w is Views.LoginWindow)
                    ?.Close();
            }
            else
            {
                ErrorMessage = "Tên đăng nhập hoặc mật khẩu không đúng.";
                MessageBox.Show(ErrorMessage, "Lỗi đăng nhập", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }
}
