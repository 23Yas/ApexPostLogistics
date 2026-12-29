using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class CsvImportPage : ContentPage
{
    public CsvImportPage()
    {
        InitializeComponent();
        BindingContext = new CsvImportViewModel(App.DataService);
    }
}
