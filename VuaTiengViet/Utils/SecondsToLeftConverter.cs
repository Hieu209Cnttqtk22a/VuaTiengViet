using System;
using System.Globalization;
using System.Windows.Data;

namespace VuaTiengViet.Utils
{
    /// <summary>
    /// MultiBinding: [0]=trackWidth, [1]=markSeconds, [2]=totalSeconds
    /// Trả về Canvas.Left cho vạch mốc; có tham số 'parameter' là độ dày vạch (px, mặc định 2).
    /// </summary>
    public class SecondsToLeftConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 3) return 0d;

            double trackWidth = ToDouble(values[0]);
            double mark = ToDouble(values[1]);
            double total = ToDouble(values[2]);

            if (trackWidth <= 0 || total <= 0) return 0d;

            double x = trackWidth * Clamp(mark / total, 0d, 1d);

            double markerWidth = 2;
            if (parameter != null && double.TryParse(parameter.ToString(), out var p) && p > 0)
                markerWidth = p;

            x -= markerWidth / 2.0;
            if (x < 0) x = 0;
            return x;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotImplementedException();

        private static double ToDouble(object v)
        {
            try { return System.Convert.ToDouble(v, CultureInfo.InvariantCulture); }
            catch { return 0d; }
        }
        private static double Clamp(double v, double min, double max)
            => v < min ? min : (v > max ? max : v);
    }
}
