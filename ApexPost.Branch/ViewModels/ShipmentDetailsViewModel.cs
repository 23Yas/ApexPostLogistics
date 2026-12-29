using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed partial class ShipmentDetailsViewModel : ObservableObject, IQueryAttributable
{
    private readonly IShipmentDataService _data;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isOverview = true;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _infoMessage;

    [ObservableProperty]
    private ShipmentDetails? _shipment;

    [ObservableProperty]
    private string _trackingNumber = string.Empty;

    /// <summary>Raised when delete needs user confirmation; page returns true to proceed.</summary>
    public event Func<Task<bool>>? ConfirmDeleteRequested;

    public ObservableCollection<ShipmentScanInfo> Scans { get; } = [];

    /// <summary>On-device counter intake records for this shipment (UC2).</summary>
    public ObservableCollection<IntakeRecord> IntakeRecords { get; } = [];

    public ShipmentDetailsViewModel(IShipmentDataService data)
    {
        _data = data;
    }

    public bool IsScans => !IsOverview;

    partial void OnIsOverviewChanged(bool value) => OnPropertyChanged(nameof(IsScans));

    /// <summary>Route query parameter: shipment-details?trackingNumber=...</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("trackingNumber", out var tn) && tn is string s && !string.IsNullOrWhiteSpace(s))
        {
            TrackingNumber = s;
            _ = LoadCoreAsync();
        }
    }

    /// <summary>Called by the page when it appears.</summary>
    public Task LoadAsync() => LoadCoreAsync();

    [RelayCommand]
    private void ShowOverview() => IsOverview = true;

    [RelayCommand]
    private void ShowScans() => IsOverview = false;

    [RelayCommand]
    private async Task ReceiveAsync()
        => await Shell.Current.GoToAsync($"intake?trackingNumber={Uri.EscapeDataString(TrackingNumber)}");

    [RelayCommand]
    private async Task LabelAsync()
        => await Shell.Current.GoToAsync($"label?trackingNumber={Uri.EscapeDataString(TrackingNumber)}");

    [RelayCommand]
    private async Task EditAsync()
    {
        if (Shipment is not null)
        {
            await Shell.Current.GoToAsync($"shipment-edit?trackingNumber={Uri.EscapeDataString(Shipment.TrackingNumber)}&edit=true");
        }
    }

    [RelayCommand]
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
            await _data.DeleteShipmentAsync(TrackingNumber);
            await Shell.Current.GoToAsync("..", true);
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

    [RelayCommand]
    private async Task Refresh() => await LoadCoreAsync();

    internal void NotifyShipmentChanged(ShipmentDetails updated)
        => Shipment = updated;

    private async Task LoadCoreAsync()
    {
        if (string.IsNullOrWhiteSpace(TrackingNumber))
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            Shipment = await _data.GetShipmentAsync(TrackingNumber);
            Scans.Clear();
            foreach (var scan in await _data.GetScansAsync(TrackingNumber))
            {
                Scans.Add(scan);
            }
            IntakeRecords.Clear();
            foreach (var record in App.Intake.LoadAll()
                         .Where(r => r.TrackingNumber.Equals(TrackingNumber, StringComparison.OrdinalIgnoreCase))
                         .OrderByDescending(r => r.ReceivedAtUtc))
            {
                IntakeRecords.Add(record);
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
