using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class DashboardViewModel : ObservableObject, IQueryAttributable
{
    private readonly IShipmentDataService _data;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private int _todayCount;

    [ObservableProperty]
    private int _inTransitCount;

    [ObservableProperty]
    private int _deliveredCount;

    [ObservableProperty]
    private int _failedCount;

    [ObservableProperty]
    private string _userName = string.Empty;

    public DashboardViewModel(IShipmentDataService data, SessionService session)
    {
        _data = data;
        _userName = session.Current?.DisplayName ?? string.Empty;
    }

    /// <summary>Called by the page when it appears.</summary>
    public Task RefreshAsync() => LoadCoreAsync();

    [RelayCommand]
    private async Task Refresh() => await LoadCoreAsync();

    [RelayCommand]
    private async Task NavigateAsync(string route)
        => await ShellNavigator.GoToTabAsync(route);

    [RelayCommand]
    private void NewShipment() => GoTo("//new-shipment");

    [RelayCommand]
    private void ViewShipments() => GoTo("//shipments");

    /// <summary>Global Scan action (bottom bar): opens the shared scanner.</summary>
    [RelayCommand]
    private async Task ScanAsync()
        => await Shell.Current.GoToAsync("scanner?purpose=find");

    /// <summary>UC1 result returned by the scanner page.</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("scanResult", out var result) || result is not string tracking)
        {
            return;
        }

        var found = query.TryGetValue("found", out var f) && f is true;
        _ = found
            ? Shell.Current.GoToAsync($"shipment-details?trackingNumber={Uri.EscapeDataString(tracking)}")
            : Shell.Current.GoToAsync($"//new-shipment?trackingNumber={Uri.EscapeDataString(tracking)}");
    }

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
