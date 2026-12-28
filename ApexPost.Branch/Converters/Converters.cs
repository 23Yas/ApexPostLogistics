using Microsoft.Maui.Controls.Xaml;
using Microsoft.Maui.Controls;


namespace ApexPost.Branch.Converters;

/// <summary>
/// Maps a shipment status string to a badge colour. Used both as a binding
/// converter (<c>Converter="{conv:StatusColor}"</c>) and from code.
/// </summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class StatusColorExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => (value as string) switch
        {
            "Created" => Color.FromArgb("#8A8F98"),
            "PickedUp" => Color.FromArgb("#3D7BFF"),
            "InTransit" => Color.FromArgb("#7B5CFF"),
            "OutForDelivery" => Color.FromArgb("#F5A623"),
            "Delivered" => Color.FromArgb("#2FBF71"),
            "Failed" => Color.FromArgb("#E5484D"),
            _ => Color.FromArgb("#8A8F98"),
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>True when the bound value is a non-empty string (error/notice labels).</summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class HasTextExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is string s && !string.IsNullOrWhiteSpace(s);

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Tab button background: active = primary, inactive = transparent.</summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class TabBackgroundExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is true ? Color.FromArgb("#512BD4") : Colors.Transparent;

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Tab button text colour: active = white, inactive = primary.</summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class TabForegroundExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is true ? Colors.White : Color.FromArgb("#512BD4");

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Inverts a boolean; handy for IsBusy -> "not busy" visibility.</summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class InverseBoolExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is bool b ? !b : true;

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is bool b ? !b : false;
}

/// <summary>Photo file path -> ImageSource (null/empty -> null for placeholder).</summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class PathToImageSourceExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is string path && File.Exists(path) ? ImageSource.FromFile(path) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>"lat,lng" string -> "18.5204° N, 73.8567° E" (null/invalid -> placeholder).</summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class CoordinatesExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        if (value is not string s)
        {
            return "—";
        }
        var parts = s.Split(',');
        if (parts.Length != 2
            || !double.TryParse(parts[0], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var lat)
            || !double.TryParse(parts[1], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var lng))
        {
            return "—";
        }
        var latHemi = lat >= 0 ? "N" : "S";
        var lngHemi = lng >= 0 ? "E" : "W";
        return $"{Math.Abs(lat):0.####}° {latHemi}, {Math.Abs(lng):0.####}° {lngHemi}";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Metres (double) -> "850 m" or "2.4 km".</summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class DistanceExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        if (value is not double metres || double.IsNaN(metres))
        {
            return "—";
        }
        return metres < 1000 ? $"{metres:0} m" : $"{metres / 1000:0.0} km";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>CSV row -> status colour: green valid, red invalid, grey pending import.</summary>
[Microsoft.Maui.Controls.Xaml.AcceptEmptyServiceProvider]
public sealed class CsvRowStateExtension : IMarkupExtension, IValueConverter
{
    public object ProvideValue(IServiceProvider serviceProvider) => this;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        if (value is not Models.CsvRow row)
        {
            return Colors.Gray;
        }
        if (!string.IsNullOrEmpty(row.Result))
        {
            return row.Result.StartsWith("Created", StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb("#1B7F3B")
                : Color.FromArgb("#B3261E");
        }
        return row.IsValid ? Color.FromArgb("#1B7F3B") : Color.FromArgb("#B3261E");
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}
