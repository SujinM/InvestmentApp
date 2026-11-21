using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using InvestmentApp.Models;

namespace InvestmentApp.Core
{
    public class ProfitBoolToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isProfit = value is bool b && b;
            string resourceKey = isProfit ? "ProfitBrush" : "LossBrush";
            if (Application.Current?.TryFindResource(resourceKey) is Brush brush)
                return brush;

            return isProfit
                ? new SolidColorBrush(Color.FromRgb(16, 185, 129))
                : new SolidColorBrush(Color.FromRgb(244, 63, 94));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    public class ProfitBoolToBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isProfit = value is bool b && b;
            string resourceKey = isProfit ? "ProfitSoftBackgroundBrush" : "LossSoftBackgroundBrush";
            if (Application.Current?.TryFindResource(resourceKey) is Brush brush)
                return brush;

            return isProfit
                ? new SolidColorBrush(Color.FromArgb(40, 16, 185, 129))
                : new SolidColorBrush(Color.FromArgb(40, 244, 63, 94));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    public class CurrencyToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is CurrencyType currency)
            {
                string key = currency switch
                {
                    CurrencyType.EUR => "EuroBadgeBrush",
                    CurrencyType.USD => "UsdBadgeBrush",
                    CurrencyType.INR => "InrBadgeBrush",
                    _ => "AccentPrimaryBrush"
                };
                if (Application.Current?.TryFindResource(key) is Brush b)
                    return b;
            }
            return new SolidColorBrush(Color.FromRgb(59, 130, 246));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    public class HexToBrushConverter : IValueConverter
    {
        private static readonly BrushConverter _converter = new BrushConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string hex && !string.IsNullOrWhiteSpace(hex))
            {
                try
                {
                    if (_converter.ConvertFromString(hex) is SolidColorBrush brush)
                        return brush;
                }
                catch
                {
                    // Ignore invalid hex
                }
            }
            return new SolidColorBrush(Color.FromRgb(59, 130, 246));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    public class NullOrEmptyToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool hasText = value != null && !string.IsNullOrWhiteSpace(value.ToString());
            return hasText ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
