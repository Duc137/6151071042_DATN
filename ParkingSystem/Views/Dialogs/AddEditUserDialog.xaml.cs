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
    /// Interaction logic for AddEditUserDialog.xaml
    /// </summary>
    public partial class AddEditUserDialog : Window
    {
        public AddEditUserDialog(ParkingSystem.Models.UserModel? user = null)
        {
            InitializeComponent();
            var vm = new AddEditUserDialogViewModel(user);
            vm.CloseAction = () =>
            {
                this.DialogResult = vm.DialogResult;
                this.Close();
            };
            this.DataContext = vm;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var vm = this.DataContext as AddEditUserDialogViewModel;
            if (vm != null)
            {
                vm.Password = PwdBox.Password;
                vm.ConfirmPassword = ConfirmPwdBox.Password;
                vm.SaveCommand.Execute(null);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            var vm = this.DataContext as AddEditUserDialogViewModel;
            if (vm != null)
                vm.CancelCommand.Execute(null);
        }
    }
}
