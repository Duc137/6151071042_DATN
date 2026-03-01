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
    /// Interaction logic for ManageVehicleTypeDialog.xaml
    /// </summary>
    public partial class ManageVehicleTypeDialog : Window
    {
        public ManageVehicleTypeDialog()
        {
            InitializeComponent();
            var vm = new ManageVehicleTypeDialogViewModel();
            vm.CloseAction = () => this.Close();
            DataContext = vm;
        }
    }
}
