using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Devices.Sensors;
using CommunityToolkit.Mvvm.Input;
using ZXing.Net.Maui;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// One scanner page reused for three purposes (UC1 find, UC3 bag, UC5 label
/// test): scanner?purpose=find|intake|bag. Returns the decoded value to the
/// caller with GoToAsync("..", parameters).
/// </summary>
public sealed partial class ScannerViewModel : ObservableObject, IQueryAttributable
{
    private readonly IShipmentDataService _data;

    [ObservableProperty]
    private string _purpose = "find";

    [ObservableProperty]
    private string _manualEntry = string.Empty;

    [ObservableProperty]
    private string _statusText = "Point the camera at a barcode";

    [ObservableProperty]
    private bool _isTorchOn;

    [ObservableProperty]
    private bool _isSupported = true;

    /// <summary>Scan feedback: brief colour flash on the status area.</summary>
    [ObservableProperty]
    private Color _flashColor = Colors.Transparent;

    /// <summary>Latest decoded value - the page binds the ZXing view to it.</summary>
    [ObservableProperty]
    private string? _scannedValue;

    /// <summary>ZXing reader options for the camera preview.</summary>
    public BarcodeReaderOptions ReaderOptions { get; } = new()
    {
        Formats = BarcodeFormats.All,
        AutoRotate = true,
        TryHarder = true,
    };

    public ScannerViewModel(IShipmentDataService data)
    {
        _data = data;
#if WINDOWS
        // ZXing camera preview is Android/iOS only; Windows falls back to manual entry.
        _isSupported = false;
        _statusText = "Camera scanning is not available on this device - enter the tracking number manually.";
#endif
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("purpose", out var p) && p is string purpose)
        {
            Purpose = purpose;
            StatusText = purpose switch
            {
                "bag" => "Scan parcels into the dispatch bag",
                "intake" => "Scan the parcel to receive",
                _ => "Point the camera at a barcode",
            };
        }
    }

    partial void OnScannedValueChanged(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            _ = HandleScanAsync(value.Trim());
        }
    }

    [RelayCommand]
    private async Task SubmitManualAsync()
    {
        var value = ManualEntry.Trim();
        if (value.Length == 0)
        {
            return;
        }
        await HandleScanAsync(value);
    }

    [RelayCommand]
    private void ToggleTorch() => IsTorchOn = !IsTorchOn;

    private async Task HandleScanAsync(string value)
    {
        FlashFeedback(success: true);
        StatusText = $"Scanned: {value}";

        if (Purpose is "bag" or "intake")
        {
            // Return the raw value to the caller (bag validates + API-checks;
            // intake just prefills the tracking field).
            await Shell.Current.GoToAsync("..", new Dictionary<string, object>
            {
                ["scanResult"] = value,
            });
            return;
        }

        // UC1: find - check the shipment exists, then open details or offer create.
        try
        {
            await _data.GetShipmentAsync(value);
            await Shell.Current.GoToAsync("..", new Dictionary<string, object>
            {
                ["scanResult"] = value,
                ["found"] = true,
            });
            // Caller (dashboard Scan action) opens shipment-details or offers create.
        }
        catch (ApiServiceException)
        {
            await Shell.Current.GoToAsync("..", new Dictionary<string, object>
            {
                ["scanResult"] = value,
                ["found"] = false,
            });
        }
        catch (Exception)
        {
            FlashFeedback(success: false);
            StatusText = "Can't reach the server. Try again.";
        }
    }

    /// <summary>Vibration + colour flash on scan/rejection (Android; no-op elsewhere).</summary>
    private void FlashFeedback(bool success)
    {
        FlashColor = success ? Color.FromArgb("#1B7F3B") : Color.FromArgb("#B3261E");
        try
        {
            Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(success ? 60 : 120));
        }
        catch (FeatureNotSupportedException)
        {
            // Vibration unsupported (e.g. some desktops) - colour flash still shows.
        }
        _ = Task.Delay(350).ContinueWith(_ => MainThread.BeginInvokeOnMainThread(() => FlashColor = Colors.Transparent));
    }
}
