using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>
/// Routed page (shipment-details?trackingNumber=...). The tracking number
/// arrives as a Shell query parameter; the page forwards it to the ViewModel.
/// </summary>
public partial class ShipmentDetailsPage : ContentPage, IQueryAttributable
{
    private readonly ShipmentDetailsViewModel _viewModel;

    public ShipmentDetailsPage()
    {
        InitializeComponent();
        _viewModel = new ShipmentDetailsViewModel(App.DataService);
        BindingContext = _viewModel;

        // Delete confirmation is a UI concern; the ViewModel asks and the
        // page answers via this visual-only hook.
        _viewModel.ConfirmDeleteRequested += () =>
            DisplayAlertAsync("Delete shipment",
                $"Delete {_viewModel.TrackingNumber}? This cannot be undone.", "Delete", "Cancel");
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _viewModel.ApplyQueryAttributes(query);

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Title = $"Shipment {_viewModel.TrackingNumber}";
        _ = _viewModel.LoadAsync();
    }
}
