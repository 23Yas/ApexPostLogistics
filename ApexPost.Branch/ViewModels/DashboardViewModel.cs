using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class DashboardViewModel : ObservableObject
{
    private readonly IShipmentDataService _data;

    private bool _isBusy;
    private string? _errorMessage;
    private int _todayCount;
    private int _inTransitCount;
    private int _deliveredCount;
    private int _failedCount;
    private string _userName = string.Empty;

    public DashboardViewModel(IShipmentDataService data, SessionService session)
    {
        _data = data;
        _userName = session.Current?.DisplayName ?? string.Empty;

        RefreshCommand = new AsyncRelayCommand(LoadCoreAsync);
        NavigateCommand = new AsyncRelayCommand(async p => await ShellNavigator.GoToTabAsync((string)p!));
        NewShipmentCommand = new RelayCommand(() => GoTo("//new-shipment"));
        ViewShipmentsCommand = new RelayCommand(() => GoTo("//shipments"));
    }

    public string UserName
    {
        get => _userName;
        set => SetProperty(ref _userName, value);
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

    public int TodayCount { get => _todayCount; private set => SetProperty(ref _todayCount, value); }
    public int InTransitCount { get => _inTransitCount; private set => SetProperty(ref _inTransitCount, value); }
    public int DeliveredCount { get => _deliveredCount; private set => SetProperty(ref _deliveredCount, value); }
    public int FailedCount { get => _failedCount; private set => SetProperty(ref _failedCount, value); }

    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand NavigateCommand { get; }
    public RelayCommand NewShipmentCommand { get; }
    public RelayCommand ViewShipmentsCommand { get; }

    /// <summary>Called by the page when it appears.</summary>
    public Task RefreshAsync() => LoadCoreAsync();

    private async Task LoadCoreAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var allTask = _data.GetShipmentsAsync(1, 50);
            var inTransitTask = _data.GetShipmentsAsync(1, 50, status: "InTransit");
            var deliveredTask = _data.GetShipmentsAsync(1, 50, status: "Delivered");
            var failedTask = _data.GetShipmentsAsync(1, 50, status: "Failed");
            await Task.WhenAll(allTask, inTransitTask, deliveredTask, failedTask);

            var all = await allTask;
            var inTransit = await inTransitTask;
            var delivered = await deliveredTask;
            var failed = await failedTask;

            var today = DateTimeOffset.UtcNow.Date;

            TodayCount = all.Items.Count(i => i.CreatedAtUtc.UtcDateTime.Date == today);
            InTransitCount = inTransit.Items.Count;
            DeliveredCount = delivered.Items.Count;
            FailedCount = failed.Items.Count;
        }
        catch (ApiServiceException ex)
        {
            ErrorMessage = FriendlyError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string FriendlyError(ApiServiceException ex) => ex.StatusCode switch
    {
        401 => "Session expired. Please sign in again.",
        403 => "You don't have permission to view this.",
        0 => "Can't reach the server. Check your connection and try again.",
        _ => ex.Detail ?? ex.Message,
    };

    private static void GoTo(string route)
    {
        try
        {
            _ = Shell.Current.GoToAsync(route);
        }
        catch (Exception)
        {
            // Shell may not be ready during startup.
        }
    }
}
