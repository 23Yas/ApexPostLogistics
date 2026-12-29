using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly SessionService _session;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _themeMode = "System";

    /// <summary>Max parcels per dispatch bag (UC3 / decision D7).</summary>
    [ObservableProperty]
    private int _bagLimit = DispatchBagViewModel.DefaultBagLimit;

    public static readonly string[] ThemeModes = ["System", "Light", "Dark"];

    public SettingsViewModel(SessionService session)
    {
        _session = session;
        _themeMode = App.ThemeMode;
        _bagLimit = Preferences.Get(DispatchBagViewModel.BagLimitPreferenceKey, DispatchBagViewModel.DefaultBagLimit);
    }

    partial void OnBagLimitChanged(int value)
    {
        var clamped = Math.Clamp(value, 1, 200);
        if (clamped != value)
        {
            BagLimit = clamped;
            return;
        }
        Preferences.Set(DispatchBagViewModel.BagLimitPreferenceKey, clamped);
    }

    /// <summary>Two-way bound to the theme picker; applies and persists immediately.</summary>
    partial void OnThemeModeChanged(string value)
    {
        App.ApplyTheme(value);
    }

    public IReadOnlyList<string> ThemeModeOptions => ThemeModes;

    public string UserEmail => _session.Current?.Email ?? string.Empty;
    public string UserRole => _session.Current?.Role ?? string.Empty;
    public string ApiBaseAddress => Services.ApiBaseAddress.Current;

    [RelayCommand]
    private void SignOut() => _session.SignOut();

    [RelayCommand]
    private async Task NavigateAsync(string route)
        => await ShellNavigator.GoToTabAsync(route);

    /// <summary>Global Scan action (bottom bar): opens the shared scanner.</summary>
    [RelayCommand]
    private async Task ScanAsync()
        => await Shell.Current.GoToAsync("scanner?purpose=find");
}
