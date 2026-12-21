using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>
/// Create mode: parameterless ctor (used by the Shell flyout item).
/// Edit mode: pass the ShipmentDetails to prefill the form.
/// </summary>
public partial class ShipmentFormPage : ContentPage
{
    public ShipmentFormPage() : this(null)
    {
    }

    public ShipmentFormPage(ShipmentDetails? existing)
    {
        InitializeComponent();
        BindingContext = new ShipmentFormViewModel(App.DataService, existing);
    }
}
