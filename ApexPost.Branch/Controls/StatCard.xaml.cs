using Microsoft.Maui.Controls;

namespace ApexPost.Branch.Controls;

/// <summary>Dashboard statistic tile: caption, big value, accent bar.</summary>
public partial class StatCard : ContentView
{
    public static readonly BindableProperty CaptionProperty = BindableProperty.Create(
        nameof(Caption), typeof(string), typeof(StatCard), string.Empty,
        propertyChanged: OnVisualChanged);

    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(string), typeof(StatCard), string.Empty,
        propertyChanged: OnVisualChanged);

    public static readonly BindableProperty AccentColorProperty = BindableProperty.Create(
        nameof(AccentColor), typeof(Color), typeof(StatCard), Color.FromArgb("#512BD4"),
        propertyChanged: OnVisualChanged);

    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Color AccentColor
    {
        get => (Color)GetValue(AccentColorProperty);
        set => SetValue(AccentColorProperty, value);
    }

    public StatCard()
    {
        InitializeComponent();
        ApplyValues();
    }

    private static void OnVisualChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is StatCard card)
        {
            card.ApplyValues();
        }
    }

    private void ApplyValues()
    {
        CaptionText.Text = Caption;
        ValueText.Text = Value;
        AccentBar.BackgroundColor = AccentColor;
    }
}
