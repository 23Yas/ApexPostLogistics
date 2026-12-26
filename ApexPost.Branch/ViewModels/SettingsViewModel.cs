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

    public static readonly string[] ThemeModes = ["System", "Light", "Dark"];

    public SettingsViewModel(SessionService session)
    {
        _session = session;
        _themeMode = App.ThemeMode;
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
