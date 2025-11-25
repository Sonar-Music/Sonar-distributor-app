using System.Globalization;
using System.Linq;
using System.Windows.Data;
using SonarDistributorApp.Models.DTOs;

namespace SonarDistributorApp.Helpers;

/// <summary>
/// Конвертер для отображения только авторов-пользователей
/// Показывает всех авторов, так как отличить пользователя от артиста можно только по контексту
/// В будущем можно добавить фильтрацию по типу автора
/// </summary>
public class UserArtistsOnlyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is System.Collections.IEnumerable enumerable)
        {
            var items = enumerable.Cast<object>().ToList();
            if (items.Any() && items.First() is AuthorDTO)
            {
                // Пока показываем всех авторов
                // В будущем можно добавить фильтрацию только пользователей
                // Например: items.Cast<AuthorDTO>().Where(a => a.ArtistId != null).Select(a => a.Pseudonym)
                return string.Join(", ", items.Cast<AuthorDTO>().Select(a => a.Pseudonym));
            }
            return string.Join(", ", items);
        }
        return string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

