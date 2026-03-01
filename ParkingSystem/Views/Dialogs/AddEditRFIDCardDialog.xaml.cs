using System.Windows;
using ParkingSystem.Models;
using ParkingSystem.ViewModels;

namespace ParkingSystem.Views.Dialogs
{
    public partial class AddEditRFIDCardDialog : Window
    {
        public AddEditRFIDCardDialog(RFIDCardModel? card = null)
        {
            InitializeComponent();
            var vm = new AddEditRFIDCardDialogViewModel(card);
            vm.CloseAction = () =>
            {
                this.DialogResult = vm.DialogResult;
                this.Close();
            };
            DataContext = vm;
        }
        public AddEditRFIDCardDialog(RFIDCardModel? card, bool isLostCardReissue)
        {
            InitializeComponent();
            var vm = new AddEditRFIDCardDialogViewModel(card, isLostCardReissue);
            vm.CloseAction = () =>
            {
                this.DialogResult = vm.DialogResult;
                this.Close();
            };
            DataContext = vm;
        }
    }
}
