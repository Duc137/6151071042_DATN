using ParkingSystem.Models;
using ParkingSystem.ViewModels;
using System.Windows;

namespace ParkingSystem
{
    public partial class MainWindow : Window
    {
        public MainWindow(UserModel user)
        {
            InitializeComponent();
            this.DataContext = new MainWindowViewModel(user);
        }


    }
}
