using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class SignInViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly SessionService _session;

    private string _email = string.Empty;
    private string _password = string.Empty;
    private bool _isBusy;
    private string? _errorMessage;
    private string? _notice;

    public SignInViewModel(IAuthService authService, SessionService session, string? notice = null)
    {
        _authService = authService;
        _session = session;
        _notice = notice ?? session.PendingNotice;

        SignInCommand = new AsyncRelayCommand(SignInAsync, CanSignIn);
        Email = string.Empty;
        Password = string.Empty;
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(Email) or nameof(Password))
            {
                ((AsyncRelayCommand)SignInCommand).RaiseCanExecuteChanged();
            }
        };
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public string? Notice
    {
        get => _notice;
        set => SetProperty(ref _notice, value);
    }

    public AsyncRelayCommand SignInCommand { get; }

    private bool CanSignIn() => !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);

    private async Task SignInAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var session = await _authService.SignInAsync(Email, Password);
            _session.SetSession(session); // App swaps the window root to AppShell
        }
        catch (ApiServiceException ex)
        {
            ErrorMessage = ex.IsUnauthorized
                ? "Invalid email or password."
                : ex.IsRateLimited
                    ? "Too many attempts. Please wait and try again."
                    : ex.Detail ?? ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Can't reach the server. Check your connection and try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
