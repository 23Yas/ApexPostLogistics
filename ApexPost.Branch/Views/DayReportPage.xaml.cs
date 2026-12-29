using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class DayReportPage : ContentPage
{
    public DayReportPage()
    {
        InitializeComponent();
        BindingContext = new DayReportViewModel();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is DayReportViewModel vm)
        {
            _ = vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
