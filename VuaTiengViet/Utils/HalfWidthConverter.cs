using System;
using System.Globalization;
using System.Windows.Data;

namespace VuaTiengViet.Utils
{
    public class HalfWidthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return 0d;
            try
            {
                double w = System.Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return Math.Max(0, w * 0.5);
            }
            catch
            {
                return 0d;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
