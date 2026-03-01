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
    /// Interaction logic for AddEditParkingFeeDialog.xaml
    /// </summary>
    public partial class AddEditParkingFeeDialog : Window
    {
        public AddEditParkingFeeDialog()
        {
            InitializeComponent();
        }
        public AddEditParkingFeeDialog(ParkingFeeModel? fee = null, List<VehicleTypeModel>? vehicleTypes = null)
        {
            InitializeComponent();
            var vm = new AddEditParkingFeeDialogViewModel(fee, vehicleTypes ?? new List<VehicleTypeModel>());
            vm.CloseAction = () =>
            {
                this.DialogResult = vm.DialogResult;
                this.Close();
            };
            this.DataContext = vm;
        }

    }
}
