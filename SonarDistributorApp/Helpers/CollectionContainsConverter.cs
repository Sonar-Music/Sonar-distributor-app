using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace SonarDistributorApp.Helpers;

public class CollectionContainsConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length >= 2 && values[0] is IList collection && values[1] != null)
        {
            return collection.Contains(values[1]);
        }
        return false;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

