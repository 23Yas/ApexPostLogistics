using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class BranchFinderPage : ContentPage
{
    public BranchFinderPage()
    {
        InitializeComponent();
        BindingContext = new BranchFinderViewModel();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is BranchFinderViewModel vm && vm.Branches.Count == 0)
        {
            _ = vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
