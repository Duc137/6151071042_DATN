using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ParkingSystem.Helpers
{
    public class MonthlyOnlyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value?.ToString() == "Monthly" ? Visibility.Visible : Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
