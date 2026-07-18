using System.Globalization;

namespace HSoft.Boardgame.Mobile.Infrastructure.Converters;

/// <summary>
/// Converts a DateTime to a boolean indicating whether that date has scheduled game sessions.
/// The session dates are stored statically and updated by <see cref="ViewModels.MainViewModel"/>.
/// </summary>
public class DateHasSessionsConverter : IValueConverter
{
    public static readonly HashSet<DateTime> DatesWithSessions = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DateTime date)
        {
            return DatesWithSessions.Contains(date.Date);
        }

        return false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
