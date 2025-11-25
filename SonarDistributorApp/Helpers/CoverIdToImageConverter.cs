using System;
using System.Globalization;
using System.Windows.Data;
using SonarDistributorApp.Models;

namespace SonarDistributorApp.Helpers;

public class CoverIdToImageConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int coverId && coverId > 0)
        {
            var config = App.AppConfig;
            return $"{config.BaseUrl}/api/blob/{coverId}";
        }
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

