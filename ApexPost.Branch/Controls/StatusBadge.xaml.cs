using System.Windows.Input;
using Microsoft.Maui.Controls;

namespace ApexPost.Branch.Controls;

/// <summary>
/// Reusable status pill. Bind <see cref="Status"/> to a shipment status string;
/// the colour comes from the shared StatusColorConverter.
/// </summary>
public partial class StatusBadge : ContentView
{
    public static readonly BindableProperty StatusProperty = BindableProperty.Create(
        nameof(Status), typeof(string), typeof(StatusBadge), "Created",
        propertyChanged: OnStatusChanged);

    public string Status
    {
        get => (string)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    public StatusBadge()
    {
        InitializeComponent();
        ApplyStatus(Status);
    }

    private static void OnStatusChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is StatusBadge badge)
        {
            badge.ApplyStatus((string)newValue);
        }
    }

    private void ApplyStatus(string status)
    {
        BadgeText.Text = status;
        var color = (Color)new Converters.StatusColorExtension().Convert(status, typeof(Color), null!, null!)!;
        Badge.Stroke = new SolidColorBrush(color);
        Badge.Background = new SolidColorBrush(new Color(color.Red, color.Green, color.Blue, 0.15f));
        BadgeText.TextColor = color;
    }
}
