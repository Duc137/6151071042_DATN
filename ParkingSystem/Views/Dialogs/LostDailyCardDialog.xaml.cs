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
    /// Interaction logic for LostDailyCardDialog.xaml
    /// </summary>
    public partial class LostDailyCardDialog : Window
    {
        public LostDailyCardDialog(LostDailyCardDialogViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
            vm.CloseAction = () => this.Close();
        }
        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            this.Close();
        }
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            this.Close();
        }

    }
}
