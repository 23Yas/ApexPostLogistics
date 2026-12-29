using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class DispatchBagPage : ContentPage, IQueryAttributable
{
    private readonly DispatchBagViewModel _viewModel;

    public DispatchBagPage()
    {
        InitializeComponent();
        _viewModel = new DispatchBagViewModel(App.DataService);
        BindingContext = _viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _viewModel.ApplyQueryAttributes(query);
}
