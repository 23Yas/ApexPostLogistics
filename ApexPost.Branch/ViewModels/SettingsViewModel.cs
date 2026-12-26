using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly SessionService _session;

    private bool _isBusy;
    private string _themeMode = "System";

    public static readonly string[] ThemeModes = ["System", "Light", "Dark"];

    public SettingsViewModel(SessionService session)
    {
        _session = session;
        _themeMode = App.ThemeMode;

        SignOutCommand = new RelayCommand(() => _session.SignOut());
        NavigateCommand = new AsyncRelayCommand(async p => await ShellNavigator.GoToTabAsync((string)p!));
    }

    /// <summary>Two-way bound to the theme picker; applies and persists immediately.</summary>
    public string ThemeMode
    {
        get => _themeMode;
        set
        {
            if (SetProperty(ref _themeMode, value))
            {
                App.ApplyTheme(value);
            }
        }
    }

    public IReadOnlyList<string> ThemeModeOptions => ThemeModes;

    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }

    public string UserEmail => _session.Current?.Email ?? string.Empty;
    public string UserRole => _session.Current?.Role ?? string.Empty;
    public string ApiBaseAddress => Services.ApiBaseAddress.Current;

    public RelayCommand SignOutCommand { get; }
    public AsyncRelayCommand NavigateCommand { get; }
}
