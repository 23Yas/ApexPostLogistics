using System.Collections.ObjectModel;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class ShipmentsViewModel : ObservableObject
{
    public static readonly string[] StatusFilters =
        ["All", "Created", "PickedUp", "InTransit", "OutForDelivery", "Delivered", "Failed"];

    private const int PageSize = 20;

    private readonly IShipmentDataService _data;

    private bool _isBusy;
    private string? _errorMessage;
    private string _searchText = string.Empty;
    private string _selectedStatus = "All";
    private int _page = 1;
    private bool _hasMore;
    private string _pageInfo = string.Empty;
    private List<ShipmentSummary> _pageItems = [];

    public ShipmentsViewModel(IShipmentDataService data)
    {
        _data = data;

        RefreshCommand = new AsyncRelayCommand(LoadFirstPageAsync);
        NavigateCommand = new AsyncRelayCommand(async p => await ShellNavigator.GoToTabAsync((string)p!));
        SelectStatusCommand = new RelayCommand(p =>
        {
            if (p is string status)
            {
                SelectedStatus = status;
            }
        });
        NextPageCommand = new AsyncRelayCommand(NextPageAsync, () => _hasMore);
        PreviousPageCommand = new AsyncRelayCommand(PreviousPageAsync, () => _page > 1);
        OpenDetailsCommand = new AsyncRelayCommand(async p =>
        {
            if (p is ShipmentSummary shipment)
            {
                var page = new Views.ShipmentDetailsPage(shipment.TrackingNumber);
                await Shell.Current.Navigation.PushAsync(page);
            }
        });
        NewShipmentCommand = new RelayCommand(() =>
        {
            try
            {
                _ = Shell.Current.GoToAsync("//new-shipment");
            }
            catch (Exception)
            {
                // Shell may not be ready.
            }
        });
    }

    /// <summary>Items currently shown (after the client-side search filter).</summary>
    public ObservableCollection<ShipmentSummary> Items { get; } = [];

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

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplyClientFilter();
            }
        }
    }

    public string SelectedStatus
    {
        get => _selectedStatus;
        set
        {
            if (SetProperty(ref _selectedStatus, value))
            {
                _ = LoadFirstPageAsync();
            }
        }
    }

    public string PageInfo
    {
        get => _pageInfo;
        private set => SetProperty(ref _pageInfo, value);
    }

    public IReadOnlyList<string> Statuses => StatusFilters;

    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand NavigateCommand { get; }
    public RelayCommand SelectStatusCommand { get; }
    public AsyncRelayCommand NextPageCommand { get; }
    public AsyncRelayCommand PreviousPageCommand { get; }
    public AsyncRelayCommand OpenDetailsCommand { get; }
    public RelayCommand NewShipmentCommand { get; }

    /// <summary>Called when the page appears.</summary>
    public Task LoadFirstPageAsync() => LoadPageAsync(1);

    private async Task NextPageAsync() => await LoadPageAsync(_page + 1);

    private async Task PreviousPageAsync() => await LoadPageAsync(_page - 1);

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
            ((AsyncRelayCommand)NextPageCommand).RaiseCanExecuteChanged();
            ((AsyncRelayCommand)PreviousPageCommand).RaiseCanExecuteChanged();
        }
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
