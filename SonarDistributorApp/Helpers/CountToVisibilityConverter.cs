using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Collections;
using System.Linq;

namespace SonarDistributorApp.Helpers;

public class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int count)
        {
            return count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        
        // Handle collections (for Authors/Artists)
        if (value is IEnumerable enumerable)
        {
            var itemCount = enumerable.Cast<object>().Count();
            return itemCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

