using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class ShipmentsViewModel : ObservableObject
{
    public static readonly string[] StatusFilters =
        ["All", "Created", "PickedUp", "InTransit", "OutForDelivery", "Delivered", "Failed"];

    private const int PageSize = 20;

    private readonly IShipmentDataService _data;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedStatus = "All";

    [ObservableProperty]
    private string _pageInfo = string.Empty;

    private int _page = 1;
    private bool _hasMore;
    private List<ShipmentSummary> _pageItems = [];

    public ShipmentsViewModel(IShipmentDataService data)
    {
        _data = data;
    }

    /// <summary>Items currently shown (after the client-side search filter).</summary>
    public ObservableCollection<ShipmentSummary> Items { get; } = [];

    public IReadOnlyList<string> Statuses => StatusFilters;

    /// <summary>Called when the page appears.</summary>
    public Task LoadFirstPageAsync() => LoadPageAsync(1);

    partial void OnSearchTextChanged(string value) => ApplyClientFilter();

    partial void OnSelectedStatusChanged(string value)
    {
        _ = LoadPageAsync(1);
        SelectStatusCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task Refresh() => await LoadPageAsync(1);

    [RelayCommand]
    private async Task NavigateAsync(string route)
        => await ShellNavigator.GoToTabAsync(route);

    [RelayCommand]
    private void SelectStatus(string? status)
    {
        if (!string.IsNullOrEmpty(status))
        {
            SelectedStatus = status;
        }
    }

    [RelayCommand(CanExecute = nameof(CanNextPage))]
    private async Task NextPageAsync() => await LoadPageAsync(_page + 1);

    [RelayCommand(CanExecute = nameof(CanPreviousPage))]
    private async Task PreviousPageAsync() => await LoadPageAsync(_page - 1);

    private bool CanNextPage() => _hasMore;
    private bool CanPreviousPage() => _page > 1;

    [RelayCommand]
    private async Task OpenDetailsAsync(ShipmentSummary? shipment)
    {
        if (shipment is not null)
        {
            await Shell.Current.GoToAsync($"shipment-details?trackingNumber={Uri.EscapeDataString(shipment.TrackingNumber)}");
        }
    }

    [RelayCommand]
    private void NewShipment()
    {
        try
        {
            _ = Shell.Current.GoToAsync("//new-shipment");
        }
        catch (Exception)
        {
            // Shell may not be ready.
        }
    }

    /// <summary>Global Scan action (bottom bar): opens the shared scanner.</summary>
    [RelayCommand]
    private async Task ScanAsync()
        => await Shell.Current.GoToAsync("scanner?purpose=find");

    private async Task LoadPageAsync(int page)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var status = SelectedStatus == "All" ? null : SelectedStatus;
            var result = await _data.GetShipmentsAsync(page, PageSize, status);

            _page = result.Page;
            _hasMore = result.HasMore;
            _pageItems = result.Items.ToList();
            ApplyClientFilter();
            PageInfo = $"Page {result.Page}";
        }
        catch (ApiServiceException ex)
        {
            ErrorMessage = FriendlyError(ex);
        }
        finally
        {
            IsBusy = false;
            NotifyPagingCommands();
        }
    }

    private void NotifyPagingCommands()
    {
        NextPageCommand.NotifyCanExecuteChanged();
        PreviousPageCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// The API has no free-text search parameter, so the search box filters the
    /// currently loaded page client-side (tracking number, recipient, city).
    /// </summary>
    private void ApplyClientFilter()
    {
        var term = SearchText?.Trim();
        Items.Clear();
        foreach (var item in _pageItems)
        {
            if (string.IsNullOrEmpty(term)
                || item.TrackingNumber.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.RecipientName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.RecipientCity.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                Items.Add(item);
            }
        }
    }

    private static string FriendlyError(ApiServiceException ex) => ex.StatusCode switch
    {
        401 => "Session expired. Please sign in again.",
        403 => "You don't have permission to view shipments.",
        0 => "Can't reach the server. Check your connection and try again.",
        _ => ex.Detail ?? ex.Message,
    };
}
