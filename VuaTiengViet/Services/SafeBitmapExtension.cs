using System;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace VuaTiengViet.Services
{
    // MarkupExtension that attempts to load a BitmapImage but returns null on failure
    public class SafeBitmapExtension : MarkupExtension
    {
        public string? Uri { get; set; }

        public SafeBitmapExtension() { }
        public SafeBitmapExtension(string uri) { Uri = uri; }

        public override object? ProvideValue(IServiceProvider serviceProvider)
        {
            if (string.IsNullOrWhiteSpace(Uri)) return null;
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource = new Uri(Uri, UriKind.RelativeOrAbsolute);
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch
            {
                // swallow and return null → Image will be empty instead of crashing XAML load
                return null;
            }
        }
    }
}
