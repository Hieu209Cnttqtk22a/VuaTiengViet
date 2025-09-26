// Utils/FractionToWidthConverter.cs
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace VuaTiengViet.Utils
{
    // width = trackWidth * (remaining / total)
    public class FractionToWidthConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type t, object p, CultureInfo c)
        {
            if (values is null || values.Length < 3) return 0d;

            if (!TryToDouble(values[0], out double track)) track = 0d;
            if (!TryToDouble(values[1], out double remaining)) remaining = 0d;
            if (!TryToDouble(values[2], out double total)) total = 0.0001d;

            total = Math.Max(0.0001, total);
            double w = track * Math.Clamp(remaining / total, 0d, 1d);
            return double.IsFinite(w) ? w : 0d;
        }

        public object[] ConvertBack(object v, Type[] t, object p, CultureInfo c) => throw new NotImplementedException();

        private static bool TryToDouble(object? value, out double result)
        {
            result = 0d;
            if (value is null) return false;
            if (value == DependencyProperty.UnsetValue) return false;

            if (value is double d)
            {
                result = d; return true;
            }

            if (value is float f)
            {
                result = f; return true;
            }

            if (value is int i)
            {
                result = i; return true;
            }

            if (value is long l)
            {
                result = l; return true;
            }

            if (value is string s)
            {
                return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out result)
                    || double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out result);
            }

            if (value is IConvertible)
            {
                try
                {
                    result = System.Convert.ToDouble(value);
                    return true;
                }
                catch
                {
                    return false;
                }
            }

            return false;
        }
    }
}
