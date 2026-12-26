using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class BagSummaryPage : ContentPage, IQueryAttributable
{
    private readonly BagSummaryViewModel _viewModel;

    public BagSummaryPage()
    {
        InitializeComponent();
        _viewModel = new BagSummaryViewModel();
        BindingContext = _viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _viewModel.ApplyQueryAttributes(query);
}
