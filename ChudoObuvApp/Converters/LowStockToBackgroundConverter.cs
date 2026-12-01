using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ChudoObuvApp.Converters
{
    public class LowStockToBackgroundConverter : IValueConverter
    {
        private static readonly SolidColorBrush CriticalStockBrush =
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF8080"));

        private static readonly SolidColorBrush NormalCardBrush =
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D2F6E7"));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isCritical && isCritical)
            {
                return CriticalStockBrush;
            }

            return NormalCardBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
