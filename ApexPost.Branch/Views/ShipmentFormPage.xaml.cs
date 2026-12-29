using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>
/// Create mode: flyout route "new-shipment" (optionally ?trackingNumber=prefill).
/// Edit mode: routed page "shipment-edit?trackingNumber=..." which loads the
/// existing shipment through the ViewModel.
/// </summary>
public partial class ShipmentFormPage : ContentPage, IQueryAttributable
{
    private readonly ShipmentFormViewModel _viewModel;

    public ShipmentFormPage()
    {
        InitializeComponent();
        _viewModel = new ShipmentFormViewModel(App.DataService);
        BindingContext = _viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _viewModel.ApplyQueryAttributes(query);
}
