using System;
using System.Globalization;
using System.Linq;
using System.Windows.Data;
using System.Windows.Media;

namespace VuaTiengViet.Utils
{
    /// <summary>
    /// Converts RemainingSeconds, TotalSeconds and optional TimerMarkers into a nice RGB brush
    /// that transitions from light green → yellow/orange → red as time runs out.
    /// Near milestones (±0.25s), the color nudges slightly toward red to accent the moment.
    /// </summary>
    public class TimeToColorBrushConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            double remaining = SafeToDouble(values, 0);
            double total = Math.Max(0.0001, SafeToDouble(values, 1));

            // Optional: milestone seconds array (double[])
            double[] milestones = values != null && values.Length >= 3 && values[2] is System.Collections.IEnumerable en
                ? en.Cast<object>().Select(SafeToDouble).Where(d => d >= 0).Distinct().OrderBy(d => d).ToArray()
                : Array.Empty<double>();

            // Progress from 0 (start: green) → 1 (end: red)
            double p = 1.0 - Clamp01(remaining / total);

            // Add a small accent toward red when near a milestone to make the shift feel responsive.
            if (milestones.Length > 0 && remaining > 0)
            {
                const double window = 0.25; // seconds around the milestone
                double accent = 0.0;
                foreach (var mk in milestones)
                {
                    double d = Math.Abs(remaining - mk);
                    if (d <= window)
                    {
                        // Nudge up to +0.08 toward red at the exact moment, fading linearly to 0.
                        accent = Math.Max(accent, 0.08 * (1.0 - d / window));
                    }
                }
                p = Clamp01(p + accent);
            }

            // Palette (nice, modern RGB colors from green to red):
            // 0.00 → green-500    (34, 197, 94)   #22C55E
            // 0.50 → yellow-500   (234, 179, 8)   #EAB308
            // 1.00 → red-600      (220, 38, 38)   #DC2626
            var stops = new[]
            {
                (pos: 0.00, col: Color.FromRgb(34, 197, 94)),
                (pos: 0.50, col: Color.FromRgb(234, 179, 8)),
                (pos: 1.00, col: Color.FromRgb(220, 38, 38)),
            };

            // Find segment and interpolate
            Color c = LerpPalette(stops, p);

            // Build a subtle horizontal gradient from a lighter tint → base color for a richer look
            Color light = Mix(c, Colors.White, 0.35); // tint by 35%
            var brush = new LinearGradientBrush(light, c, new System.Windows.Point(0, 0), new System.Windows.Point(1, 0))
            {
                MappingMode = BrushMappingMode.RelativeToBoundingBox
            };
            // Freeze for perf if possible
            if (brush.CanFreeze) brush.Freeze();
            return brush;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotSupportedException();

        private static double SafeToDouble(object[] arr, int idx)
        {
            if (arr == null || idx < 0 || idx >= arr.Length) return 0.0;
            return SafeToDouble(arr[idx]);
        }

        private static double SafeToDouble(object? v)
        {
            if (v == null) return 0.0;
            try
            {
                if (v is double d) return d;
                if (v is float f) return f;
                if (v is int i) return i;
                if (v is long l) return l;
                if (v is decimal m) return (double)m;
                if (double.TryParse(System.Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out var pr))
                    return pr;
            }
            catch { }
            return 0.0;
        }

        private static double Clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);

        private static Color LerpPalette((double pos, Color col)[] stops, double t)
        {
            if (stops == null || stops.Length == 0) return Colors.White;
            if (t <= stops[0].pos) return stops[0].col;
            if (t >= stops[^1].pos) return stops[^1].col;

            for (int i = 0; i < stops.Length - 1; i++)
            {
                var a = stops[i];
                var b = stops[i + 1];
                if (t >= a.pos && t <= b.pos)
                {
                    double u = (t - a.pos) / (b.pos - a.pos);
                    // Smoothstep for a softer transition
                    u = u * u * (3 - 2 * u);
                    return Lerp(a.col, b.col, u);
                }
            }
            return stops[^1].col;
        }

        private static Color Lerp(Color a, Color b, double t)
        {
            byte r = (byte)Math.Round(a.R + (b.R - a.R) * t);
            byte g = (byte)Math.Round(a.G + (b.G - a.G) * t);
            byte bl = (byte)Math.Round(a.B + (b.B - a.B) * t);
            return Color.FromRgb(r, g, bl);
        }

        private static Color Mix(Color a, Color b, double t)
        {
            t = Clamp01(t);
            return Lerp(a, b, t);
        }
    }
}
