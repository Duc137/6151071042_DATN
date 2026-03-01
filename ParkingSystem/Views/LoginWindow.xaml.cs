using System.Windows;
using ParkingSystem.ViewModels;

namespace ParkingSystem.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is LoginViewModel vm)
            {
                vm.DoLogin(PasswordBox.Password); // Truyền password cho ViewModel
            }
        }
    }
}
