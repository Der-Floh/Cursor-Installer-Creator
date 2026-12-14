using System.Globalization;

using Avalonia.Data.Converters;

namespace Cursor_Installer_Creator.Views.Converters;

public sealed class BoolToTextConverter : IValueConverter
{
    public string TrueText { get; set; } = string.Empty;
    public string FalseText { get; set; } = string.Empty;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? TrueText : FalseText;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException($"{nameof(BoolToTextConverter)} only converts one way.");
}
