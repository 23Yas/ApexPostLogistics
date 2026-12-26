using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class SignInViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly SessionService _session;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _notice;

    public SignInViewModel(IAuthService authService, SessionService session, string? notice = null)
    {
        _authService = authService;
        _session = session;
        _notice = notice ?? session.PendingNotice;
    }

    private bool CanSignIn() => !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);

    [RelayCommand(CanExecute = nameof(CanSignIn))]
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

    partial void OnEmailChanged(string value) => SignInCommand.NotifyCanExecuteChanged();
    partial void OnPasswordChanged(string value) => SignInCommand.NotifyCanExecuteChanged();
}
