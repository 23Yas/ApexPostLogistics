using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Devices.Sensors;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Storage;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// UC3 dispatch bag: continuous scanning with duplicate rejection, unknown
/// tracking rejection (checked against the API), a live count and a bag limit
/// from Settings. "Close bag" passes the DispatchBag object to bag-summary via
/// ShellNavigationQueryParameters.
/// </summary>
public sealed partial class DispatchBagViewModel : ObservableObject, IQueryAttributable
{
    public const string BagLimitPreferenceKey = "DispatchBagLimit";
    public const int DefaultBagLimit = 20;

    private readonly IShipmentDataService _data;

    [ObservableProperty]
    private string _scanInput = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private int _duplicatesRejected;

    [ObservableProperty]
    private bool _isFull;

    private readonly DispatchBag _bag = new()
    {
        StartedAtUtc = DateTimeOffset.UtcNow,
        Limit = Preferences.Get(BagLimitPreferenceKey, DefaultBagLimit),
    };

    public DispatchBagViewModel(IShipmentDataService data)
    {
        _data = data;
    }

    public ObservableCollection<BagItem> Items { get; } = [];
    public int Count => Items.Count;
    public int Limit => _bag.Limit;
    public string CountText => $"{Items.Count} of {Limit} scanned";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        // Returning from the scanner page with ".." parameters.
        if (query.TryGetValue("scanResult", out var result) && result is string tracking)
        {
            _ = AddScanAsync(tracking);
        }
    }

    partial void OnDuplicatesRejectedChanged(int value)
    {
        _bag.DuplicatesRejected = value;
        OnPropertyChanged(nameof(CountText));
    }

    [RelayCommand]
    private void ScanWithCamera()
        => _ = Shell.Current.GoToAsync("scanner?purpose=bag");

    [RelayCommand]
    private async Task AddScanAsync()
    {
        var tracking = ScanInput.Trim().ToUpperInvariant();
        if (tracking.Length == 0)
        {
            return;
        }
        ScanInput = string.Empty;
        await AddScanAsync(tracking);
    }

    private async Task AddScanAsync(string tracking)
    {
        if (Items.Any(i => i.TrackingNumber.Equals(tracking, StringComparison.OrdinalIgnoreCase)))
        {
            DuplicatesRejected++;
            StatusMessage = $"Duplicate rejected: {tracking} is already in the bag.";
            try { Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(120)); }
            catch (FeatureNotSupportedException) { }
            return;
        }

        if (Items.Count >= Limit)
        {
            IsFull = true;
            StatusMessage = $"Bag is full ({Limit} items). Close the bag to start a new one.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Checking shipment...";
        try
        {
            var shipment = await _data.GetShipmentAsync(tracking);
            Items.Add(new BagItem
            {
                TrackingNumber = shipment.TrackingNumber,
                RecipientName = shipment.RecipientName,
                City = shipment.RecipientCity,
            });
            _bag.Items.Add(Items[^1]);
            IsFull = Items.Count >= Limit;
            StatusMessage = Items.Count >= Limit
                ? $"Bag full - {Items.Count} of {Limit}. Close the bag to finish."
                : $"Added {tracking} ({Items.Count} of {Limit})";
            OnPropertyChanged(nameof(Count));
            OnPropertyChanged(nameof(CountText));
        }
        catch (ApiServiceException ex) when (ex.StatusCode == 404)
        {
            StatusMessage = $"Unknown shipment rejected: {tracking} was not found.";
        }
        catch (ApiServiceException ex)
        {
            StatusMessage = ex.Detail ?? ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CloseBagAsync()
    {
        _bag.EndedAtUtc = DateTimeOffset.UtcNow;
        await Shell.Current.GoToAsync("bag-summary", new ShellNavigationQueryParameters
        {
            { "Bag", _bag },
        });
    }
}
