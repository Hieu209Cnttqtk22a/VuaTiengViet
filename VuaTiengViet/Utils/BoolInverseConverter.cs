using System;
using System.Globalization;
using System.Windows.Data;

namespace VuaTiengViet.Utils
{
    // Simple bool inverter for XAML bindings
    [ValueConversion(typeof(bool), typeof(bool))]
    public class BoolInverseConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b) return !b;
            return Binding.DoNothing!;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b) return !b;
            return Binding.DoNothing!;
        }
    }
}
