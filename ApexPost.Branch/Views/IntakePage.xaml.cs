using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class IntakePage : ContentPage, IQueryAttributable
{
    private readonly IntakeViewModel _viewModel;

    public IntakePage()
    {
        InitializeComponent();
        _viewModel = new IntakeViewModel(App.DataService);
        BindingContext = _viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _viewModel.ApplyQueryAttributes(query);
}
