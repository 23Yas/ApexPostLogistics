using Microsoft.Maui.Controls;

namespace ApexPost.Branch.Controls;

/// <summary>
/// Custom floating bottom bar (a ContentView, not a Shell TabBar). Tapping a
/// button navigates to its route unless it is already the active route.
/// </summary>
public partial class BottomNavBar : ContentView
{
    public static readonly BindableProperty ActiveRouteProperty = BindableProperty.Create(
        nameof(ActiveRoute), typeof(string), typeof(BottomNavBar), "dashboard",
        propertyChanged: OnActiveRouteChanged);

    public string ActiveRoute
    {
        get => (string)GetValue(ActiveRouteProperty);
        set => SetValue(ActiveRouteProperty, value);
    }

    public BottomNavBar()
    {
        InitializeComponent();
        ApplyActiveRoute(ActiveRoute);
    }

    private static void OnActiveRouteChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is BottomNavBar bar)
        {
            bar.ApplyActiveRoute((string)newValue);
        }
    }

    private void ApplyActiveRoute(string route)
    {
        DashboardButton.BackgroundColor = route == "dashboard" ? Color.FromArgb("#512BD4") : Colors.Transparent;
        DashboardButton.TextColor = route == "dashboard" ? Colors.White : Color.FromArgb("#512BD4");

        ShipmentsButton.BackgroundColor = route == "shipments" ? Color.FromArgb("#512BD4") : Colors.Transparent;
        ShipmentsButton.TextColor = route == "shipments" ? Colors.White : Color.FromArgb("#512BD4");

        SettingsButton.BackgroundColor = route == "settings" ? Color.FromArgb("#512BD4") : Colors.Transparent;
        SettingsButton.TextColor = route == "settings" ? Colors.White : Color.FromArgb("#512BD4");
    }

    private async void OnNavClicked(object? sender, EventArgs e)
    {
        var route = sender switch
        {
            _ when ReferenceEquals(sender, DashboardButton) => "dashboard",
            _ when ReferenceEquals(sender, ShipmentsButton) => "shipments",
            _ when ReferenceEquals(sender, SettingsButton) => "settings",
            _ => ActiveRoute,
        };

        if (route == ActiveRoute)
        {
            return; // already on this route - don't navigate again
        }

        try
        {
            await Shell.Current.GoToAsync($"//{route}");
        }
        catch (Exception)
        {
            // Navigation can fail if Shell is not ready; ignore.
        }
    }
}
