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
    /// Interaction logic for AddEditVehicleDialog.xaml
    /// </summary>
    public partial class AddEditVehicleDialog : Window
    {
        public AddEditVehicleDialog(VehicleModel? vehicle = null, bool isLicensePlateReadonly = false)
        {
            InitializeComponent();
            var vm = new AddEditVehicleDialogViewModel(vehicle, isLicensePlateReadonly);
            vm.CloseAction = () =>
            {
                this.DialogResult = vm.DialogResult;
                this.Close();
            };
            DataContext = vm;
        }
    }
}
