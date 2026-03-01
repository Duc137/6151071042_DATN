using System;
using System.Globalization;
using System.Windows.Data;

namespace ParkingSystem.Helpers
{
    public class NullToBoolConverter : IValueConverter
    {
        // Nếu value khác null trả true (Enable), null thì trả false (Disable)
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value != null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
