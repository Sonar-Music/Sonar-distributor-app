using System.Globalization;
using System.Linq;
using System.Windows.Data;
using SonarDistributorApp.Models.DTOs;

namespace SonarDistributorApp.Helpers;

public class CollectionToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is System.Collections.IEnumerable enumerable)
        {
            // If it's a collection of AuthorDTO, extract Pseudonym
            var items = enumerable.Cast<object>().ToList();
            if (items.Any() && items.First() is AuthorDTO)
            {
                return string.Join(", ", items.Cast<AuthorDTO>().Select(a => a.Pseudonym));
            }
            // Otherwise, convert to string as before
            return string.Join(", ", items);
        }
        return string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

