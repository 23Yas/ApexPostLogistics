using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentsPage : ContentPage
{
    private readonly ShipmentsViewModel _viewModel;

    public ShipmentsPage()
    {
        InitializeComponent();
        _viewModel = new ShipmentsViewModel(App.DataService);
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Refresh from the API every time the page appears (e.g. after a
        // create/edit/delete pushed on top of it).
        _ = _viewModel.LoadFirstPageAsync();
    }
}
