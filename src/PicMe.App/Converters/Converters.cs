using System.Globalization;
using PicMe.Shared;

namespace PicMe.Converters;

public class MomentStatusToTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is MomentStatus status
            ? status switch
            {
                MomentStatus.Pending => "wartet auf die zweite Hälfte",
                MomentStatus.Completed => "vollständig – uns",
                MomentStatus.Expired => "Zeitfenster abgelaufen",
                _ => string.Empty
            }
            : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class MomentStatusToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is MomentStatus status
            ? status switch
            {
                MomentStatus.Pending => Color.FromArgb("#E9A200"),
                MomentStatus.Completed => Color.FromArgb("#2FB170"),
                MomentStatus.Expired => Color.FromArgb("#B0B0B0"),
                _ => Colors.Gray
            }
            : Colors.Gray;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && !b;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && !b;
}

/// <summary>Liefert true, wenn der String nicht leer ist (z. B. für Fehleranzeige).</summary>
public class StringNotEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string s && !string.IsNullOrWhiteSpace(s);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
