using System;
using System.Globalization;
using System.Windows.Data;

namespace ParkingSystem.Helpers
{
    public class BoolToStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int i)
                return i == 1 ? "Đang sử dụng" : "Chưa dùng";
            if (value is bool b)
                return b ? "Đang sử dụng" : "Chưa dùng";
            return "Không rõ";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
