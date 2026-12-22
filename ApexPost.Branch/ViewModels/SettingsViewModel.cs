using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly SessionService _session;

    private bool _isBusy;
    private bool _isDarkTheme;

    public SettingsViewModel(SessionService session)
    {
        _session = session;
        _isDarkTheme = Application.Current?.UserAppTheme == AppTheme.Dark
            || (Application.Current?.UserAppTheme == AppTheme.Unspecified
                && Application.Current?.RequestedTheme == AppTheme.Dark);

        SignOutCommand = new RelayCommand(() => _session.SignOut());
        NavigateCommand = new AsyncRelayCommand(async p => await ShellNavigator.GoToTabAsync((string)p!));
    }

    /// <summary>Two-way bound to the theme switch; applies immediately.</summary>
    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (SetProperty(ref _isDarkTheme, value) && Application.Current is not null)
            {
                Application.Current.UserAppTheme = value ? AppTheme.Dark : AppTheme.Light;
            }
        }
    }

    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }

    public string UserEmail => _session.Current?.Email ?? string.Empty;
    public string UserRole => _session.Current?.Role ?? string.Empty;
    public string ApiBaseAddress => Services.ApiBaseAddress.Current;

    public RelayCommand SignOutCommand { get; }
    public AsyncRelayCommand NavigateCommand { get; }
}
