using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch.Views;

public partial class ScannerPage : ContentPage, IQueryAttributable
{
    private readonly ScannerViewModel _viewModel;

    public ScannerPage()
    {
        InitializeComponent();
        _viewModel = new ScannerViewModel(App.DataService);
        BindingContext = _viewModel;

#if ANDROID || IOS
        if (_viewModel.IsSupported)
        {
            var reader = new CameraBarcodeReaderView
            {
                IsDetecting = true,
                Options = new ZXing.Net.Maui.BarcodeReaderOptions
                {
                    Formats = ZXing.Net.Maui.BarcodeFormat.QrCode | ZXing.Net.Maui.BarcodeFormat.Code128
                        | ZXing.Net.Maui.BarcodeFormat.Code39 | ZXing.Net.Maui.BarcodeFormat.DataMatrix,
                    TryHarder = true,
                },
            };
            reader.BarcodesDetected += (_, args) =>
            {
                var value = args.Results.FirstOrDefault()?.Value;
                if (!string.IsNullOrWhiteSpace(value))
                {
                    MainThread.BeginInvokeOnMainThread(() => _viewModel.ScannedValue = value);
                }
            };
            // Insert behind the overlay frame (index 1 keeps overlay on top).
            var host = (Grid)((Grid)Content).Children[0];
            host.Children.Insert(0, reader);
            FallbackPanel.IsVisible = false;
        }
#endif
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
        => _viewModel.ApplyQueryAttributes(query);
}
