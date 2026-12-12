using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Assignment.Converters
{
    //Prioritet 1 - Red, 2 - Yellow, 3 - Green
    [ValueConversion(typeof(int), typeof(Brush))]
    public class PriorityToBrushConverter : IValueConverter
    {
        public static Color GetColor(int priority)
        {
            switch (priority)
            {
                case 1: return Colors.Red;
                case 2: return Colors.Yellow;
                case 3: return Colors.Green;
                default: return Colors.Transparent;
            }
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is int priority)) return Brushes.Transparent;

            var brush = new SolidColorBrush(GetColor(priority));
            brush.Freeze();
            return brush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
