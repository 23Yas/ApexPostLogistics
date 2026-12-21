using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>
/// Pushed onto the Shell stack with the tracking number; the ViewModel loads
/// the shipment and its scans through IShipmentDataService.
/// </summary>
public partial class ShipmentDetailsPage : ContentPage
{
    private readonly ShipmentDetailsViewModel _viewModel;

    public ShipmentDetailsPage(string trackingNumber)
    {
        InitializeComponent();
        _viewModel = new ShipmentDetailsViewModel(App.DataService, trackingNumber);
        BindingContext = _viewModel;
        Title = $"Shipment {trackingNumber}";

        // Delete confirmation is a UI concern; the ViewModel asks and the
        // page answers via this visual-only hook.
        _viewModel.ConfirmDeleteRequested += async () =>
            await DisplayAlert("Delete shipment",
                $"Delete {trackingNumber}? This cannot be undone.", "Delete", "Cancel");
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = _viewModel.LoadAsync();
    }
}
