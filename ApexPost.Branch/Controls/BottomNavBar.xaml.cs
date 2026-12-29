using System.Windows.Input;
using Microsoft.Maui.Controls;

namespace ApexPost.Branch.Controls;

/// <summary>
/// Custom floating bottom bar (a ContentView, not a Shell TabBar). Buttons are
/// bound to a NavigationCommand supplied by the page's ViewModel, which calls
/// ShellNavigator.GoToTabAsync; this control only highlights the active route.
/// </summary>
public partial class BottomNavBar : ContentView
{
    public static readonly BindableProperty ActiveRouteProperty = BindableProperty.Create(
        nameof(ActiveRoute), typeof(string), typeof(BottomNavBar), "dashboard",
        propertyChanged: OnActiveRouteChanged);

    public static readonly BindableProperty NavigationCommandProperty = BindableProperty.Create(
        nameof(NavigationCommand), typeof(ICommand), typeof(BottomNavBar));

    public static readonly BindableProperty ScanCommandProperty = BindableProperty.Create(
        nameof(ScanCommand), typeof(ICommand), typeof(BottomNavBar));

    public string ActiveRoute
    {
        get => (string)GetValue(ActiveRouteProperty);
        set => SetValue(ActiveRouteProperty, value);
    }

    public ICommand? NavigationCommand
    {
        get => (ICommand?)GetValue(NavigationCommandProperty);
        set => SetValue(NavigationCommandProperty, value);
    }

    public ICommand? ScanCommand
    {
        get => (ICommand?)GetValue(ScanCommandProperty);
        set => SetValue(ScanCommandProperty, value);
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
}
