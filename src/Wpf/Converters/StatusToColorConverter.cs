using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Migrix.Domain.Enums;

namespace Migrix.Wpf.Converters;

public sealed class StatusToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is MigrationStatus status)
        {
            return status switch
            {
                MigrationStatus.Completed => new SolidColorBrush(Color.FromRgb(56, 142, 60)),
                MigrationStatus.Failed => new SolidColorBrush(Color.FromRgb(211, 47, 47)),
                MigrationStatus.PartiallyCompleted => new SolidColorBrush(Color.FromRgb(245, 124, 0)),
                MigrationStatus.Extracting
                    or MigrationStatus.Transforming or MigrationStatus.Populating
                    or MigrationStatus.Exporting => new SolidColorBrush(Color.FromRgb(25, 118, 210)),
                MigrationStatus.Cancelled => new SolidColorBrush(Color.FromRgb(158, 158, 158)),
                _ => new SolidColorBrush(Color.FromRgb(117, 117, 117))
            };
        }

        return Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
