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
using ParkingSystem.ViewModels;

namespace ParkingSystem.Views.Dialogs
{
    /// <summary>
    /// Interaction logic for VehicleHistoryDialog.xaml
    /// </summary>
    public partial class VehicleHistoryDialog : Window
    {
        public VehicleHistoryDialog(int vehicleId)
        {
            InitializeComponent();
            DataContext = new VehicleHistoryDialogViewModel(vehicleId);
        }
    }
}
