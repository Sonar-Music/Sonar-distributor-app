using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace SonarDistributorApp.Helpers;

public class LogLevelToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string level)
        {
            return level switch
            {
                "REQUEST" => new SolidColorBrush(Color.FromRgb(76, 175, 80)), // #4CAF50
                "RESPONSE" => new SolidColorBrush(Color.FromRgb(33, 150, 243)), // #2196F3
                "ERROR" => new SolidColorBrush(Color.FromRgb(255, 82, 82)), // #FF5252
                _ => new SolidColorBrush(Colors.White)
            };
        }
        return new SolidColorBrush(Colors.White);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

