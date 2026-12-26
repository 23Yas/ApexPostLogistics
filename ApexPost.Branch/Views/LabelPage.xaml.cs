using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class LabelPage : ContentPage, IQueryAttributable
{
    private readonly LabelViewModel _viewModel;

    public LabelPage()
    {
        InitializeComponent();
        _viewModel = new LabelViewModel(App.DataService);
        BindingContext = _viewModel;

        // ZXing generator: QR for phones, Code 128 for laser scanners.
        QrBarcode.Format = ZXing.Net.Maui.BarcodeFormat.QrCode;
        CodeBarcode.Format = ZXing.Net.Maui.BarcodeFormat.Code128;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _viewModel.ApplyQueryAttributes(query);
}
