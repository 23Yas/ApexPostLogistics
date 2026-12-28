using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>UC4 printable label: QR + Code 128 barcode of the tracking number.</summary>
public sealed partial class LabelViewModel : ObservableObject, IQueryAttributable
{
    private readonly IShipmentDataService _data;

    [ObservableProperty]
    private string _trackingNumber = string.Empty;

    [ObservableProperty]
    private ShipmentDetails? _shipment;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    public LabelViewModel(IShipmentDataService data)
    {
        _data = data;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("trackingNumber", out var tn) && tn is string s && !string.IsNullOrWhiteSpace(s))
        {
            TrackingNumber = s;
            _ = LoadAsync();
        }
    }

    /// <summary>Share the tracking number/label details via the OS share sheet.</summary>
    [RelayCommand]
    private async Task ShareAsync()
    {
        if (Shipment is null)
        {
            return;
        }
        try
        {
            await Share.Default.RequestAsync(new ShareTextRequest
            {
                Text = $"ApexPost shipment {Shipment.TrackingNumber}\n"
                     + $"To: {Shipment.RecipientName}, {Shipment.RecipientCity}\n"
                     + $"Weight: {Shipment.WeightKg:0.##} kg • Price: £{Shipment.Price:0.00}",
                Title = "Shipment label",
            });
        }
        catch (Exception)
        {
            // Share sheet unavailable - ignore.
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            Shipment = await _data.GetShipmentAsync(TrackingNumber);
        }
        catch (ApiServiceException ex)
        {
            ErrorMessage = ex.StatusCode == 404 ? "Shipment not found." : (ex.Detail ?? ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
