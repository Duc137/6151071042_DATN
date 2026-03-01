using ParkingSystem.Models;
using ParkingSystem.ViewModels;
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
using System.Windows.Shapes;

namespace ParkingSystem.Views.Dialogs
{
    /// <summary>
    /// Interaction logic for ChangePasswordDialog.xaml
    /// </summary>
    public partial class ChangePasswordDialog : Window
    {
        public ChangePasswordDialog(UserModel user)
        {
            InitializeComponent();
            var vm = new ChangePasswordDialogViewModel(user);
            vm.CloseAction = () => this.Close();
            this.DataContext = vm;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            var vm = DataContext as ChangePasswordDialogViewModel;
            if (vm != null)
            {
                vm.OldPassword = pbOldPassword.Password;
                vm.NewPassword = pbNewPassword.Password;
                vm.ConfirmPassword = pbConfirmPassword.Password;
                vm.SaveCommand.Execute(null);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}
