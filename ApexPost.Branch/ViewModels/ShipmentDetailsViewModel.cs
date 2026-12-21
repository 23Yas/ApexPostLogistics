using System.Collections.ObjectModel;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

public sealed class ShipmentDetailsViewModel : ObservableObject
{
    private readonly IShipmentDataService _data;
    private readonly string _trackingNumber;

    private bool _isBusy;
    private bool _isOverview = true;
    private string? _errorMessage;
    private string? _infoMessage;
    private ShipmentDetails? _shipment;

    /// <summary>Raised when delete needs user confirmation; page returns true to proceed.</summary>
    public event Func<Task<bool>>? ConfirmDeleteRequested;

    public ShipmentDetailsViewModel(IShipmentDataService data, string trackingNumber)
    {
        _data = data;
        _trackingNumber = trackingNumber;

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        ShowOverviewCommand = new RelayCommand(() => IsOverview = true);
        ShowScansCommand = new RelayCommand(() => IsOverview = false);
        EditCommand = new AsyncRelayCommand(async _ =>
        {
            if (Shipment is not null)
            {
                var page = new Views.ShipmentFormPage(Shipment);
                await Shell.Current.Navigation.PushAsync(page);
            }
        });
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
    }

    public ObservableCollection<ShipmentScanInfo> Scans { get; } = [];

    public ShipmentDetails? Shipment
    {
        get => _shipment;
        private set => SetProperty(ref _shipment, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public bool IsOverview
    {
        get => _isOverview;
        set
        {
            if (SetProperty(ref _isOverview, value))
            {
                OnPropertyChanged(nameof(IsScans));
            }
        }
    }

    public bool IsScans => !_isOverview;

    public string? ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public string? InfoMessage
    {
        get => _infoMessage;
        set => SetProperty(ref _infoMessage, value);
    }

    public string TrackingNumber => _trackingNumber;

    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand ShowOverviewCommand { get; }
    public RelayCommand ShowScansCommand { get; }
    public AsyncRelayCommand EditCommand { get; }
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>Called by the page when it appears.</summary>
    public Task LoadAsync() => LoadCoreAsync();

    private async Task LoadCoreAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            Shipment = await _data.GetShipmentAsync(_trackingNumber);
            Scans.Clear();
            foreach (var scan in await _data.GetScansAsync(_trackingNumber))
            {
                Scans.Add(scan);
            }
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

    private async Task DeleteAsync()
    {
        if (ConfirmDeleteRequested is not null && !await ConfirmDeleteRequested())
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _data.DeleteShipmentAsync(_trackingNumber);
            await Shell.Current.Navigation.PopAsync();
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

    internal void NotifyShipmentChanged(ShipmentDetails updated)
        => Shipment = updated;

    private static string FriendlyError(ApiServiceException ex) => ex.StatusCode switch
    {
        401 => "Session expired. Please sign in again.",
        403 => "You don't have permission to delete this shipment.",
        404 => "Shipment not found.",
        409 => ex.Detail ?? "This shipment cannot be deleted in its current status.",
        0 => "Can't reach the server. Check your connection and try again.",
        _ => ex.Detail ?? ex.Message,
    };
}
