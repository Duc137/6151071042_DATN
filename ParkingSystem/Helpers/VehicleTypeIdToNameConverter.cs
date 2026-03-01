using System;
using System.Globalization;
using System.Windows.Data;
using ParkingSystem.ViewModels;
using System.Windows.Controls;

namespace ParkingSystem.Views
{
    public class VehicleTypeIdToNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var dataGrid = parameter as DataGrid;
            var vm = dataGrid?.DataContext as ParkingSystem.ViewModels.ParkingFeeManagementViewModel;
            if (vm == null || !(value is int id)) return value?.ToString();
            return vm.GetVehicleTypeName(id);
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
