using System;
using System.Globalization;
using System.Windows.Data;

namespace SonarDistributorApp.Helpers;

public class TrackCountConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length >= 2)
        {
            // First value is Tracks.Count (loaded tracks)
            // Second value is Album.TrackCount (total tracks from album data)
            var loadedCount = values[0] is int loaded ? loaded : 0;
            var albumCount = values[1] is int album ? album : 0;
            
            // Use loaded count if available, otherwise use album count
            var count = loadedCount > 0 ? loadedCount : albumCount;
            
            // If target type is string, convert to string
            if (targetType == typeof(string))
            {
                return count.ToString();
            }
            
            return count;
        }
        return targetType == typeof(string) ? "0" : 0;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

