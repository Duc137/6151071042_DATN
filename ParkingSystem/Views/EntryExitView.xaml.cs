using ParkingSystem.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ParkingSystem.Views.Dialogs;

namespace ParkingSystem.Views
{
    /// <summary>
    /// Interaction logic for EntryExitView.xaml
    /// </summary>
    public partial class EntryExitView : UserControl
    {
        public EntryExitView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            RfidInputBox.Focus();
            Keyboard.Focus(RfidInputBox);
        }

        private void RfidInputBox_KeyDown(object sender, KeyEventArgs e)
        {
            var tb = sender as TextBox;
            if (tb.Text.Length == 10 && (e.Key == Key.Enter || e.Key == Key.Return))
            {
                if (DataContext is ViewModels.EntryExitViewModel vm)
                    vm.ScanCardAsync(tb.Text);
                tb.Clear();
                e.Handled = true;
            }
        }

        private void RfidInputBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            RfidInputBox.Focus();
            Keyboard.Focus(RfidInputBox);
        }
        private void BtnUploadDemoImage_Click(object sender, RoutedEventArgs e)
        {
            var vm = DataContext as ParkingSystem.ViewModels.EntryExitViewModel;
            var dlg = new UploadImageDialog(vm);

            dlg.ShowDialog();
        }

        private void BtnOpenLogSearch_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new ParkingSystem.Views.Dialogs.LogSearchDialog();
            dlg.ShowDialog();
        }

        private void BtnChangePassword_Click(object sender, RoutedEventArgs e)
        {
            var userRepo = new ParkingSystem.Services.UserRepository();
            var user = userRepo.GetByUsernameAsync(ParkingSystem.Helpers.CurrentUser.Username).Result;
            if (user != null)
            {
                var dlg = new ParkingSystem.Views.Dialogs.ChangePasswordDialog(user);
                dlg.ShowDialog();
            }
            else
            {
                MessageBox.Show("Không tìm thấy thông tin người dùng!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            var confirm = MessageBox.Show(
                "Bạn có chắc chắn muốn đăng xuất không?",
                "Xác nhận đăng xuất",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            if (DataContext is ParkingSystem.ViewModels.EntryExitViewModel vm)
                await vm.StopCameraAsync();

            ParkingSystem.Helpers.CurrentUser.Username = "";
            ParkingSystem.Helpers.CurrentUser.UserId = 0;

            var loginWindow = new ParkingSystem.Views.LoginWindow();
            Application.Current.MainWindow = loginWindow;
            loginWindow.Show();

            // Đóng tất cả window khác
            foreach (Window win in Application.Current.Windows)
            {
                if (win != loginWindow)
                {
                    win.Close();
                    break; 
                }
            }
        }
    }
}
