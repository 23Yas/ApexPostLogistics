using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels;

/// <summary>Create/edit shipment form. The API stays the final judge: 400
/// field errors are shown beside the matching inputs.</summary>
public sealed class ShipmentFormViewModel : ObservableObject
{
    public static readonly string[] StatusOptions =
        ["Created", "PickedUp", "InTransit", "OutForDelivery", "Delivered", "Failed"];

    private readonly IShipmentDataService _data;
    private readonly ShipmentDetails? _existing;

    private bool _isBusy;
    private bool _isEdit;
    private string? _errorMessage;

    private string _trackingNumber = string.Empty;
    private string _weightKg = string.Empty;
    private string _price = string.Empty;
    private string _recipientName = string.Empty;
    private string _recipientPhone = string.Empty;
    private string _recipientAddress = string.Empty;
    private string _recipientCity = string.Empty;
    private string _status = "Created";

    private string? _trackingNumberError;
    private string? _weightKgError;
    private string? _priceError;
    private string? _recipientNameError;
    private string? _recipientPhoneError;
    private string? _recipientAddressError;
    private string? _recipientCityError;
    private string? _statusError;

    public ShipmentFormViewModel(IShipmentDataService data, ShipmentDetails? existing = null)
    {
        _data = data;
        _existing = existing;
        _isEdit = existing is not null;

        if (existing is not null)
        {
            _trackingNumber = existing.TrackingNumber;
            _weightKg = existing.WeightKg.ToString("0.##");
            _price = existing.Price.ToString("0.##");
            _recipientName = existing.RecipientName;
            _recipientPhone = existing.RecipientPhone;
            _recipientAddress = existing.RecipientAddress;
            _recipientCity = existing.RecipientCity;
            _status = existing.Status;
        }

        SaveCommand = new AsyncRelayCommand(SaveAsync, CanSave);
        CancelCommand = new AsyncRelayCommand(async _ => await GoBackAsync());

        // Re-evaluate CanExecute whenever any field changes.
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(TrackingNumber) or nameof(WeightKg) or nameof(Price)
                or nameof(RecipientName) or nameof(RecipientPhone) or nameof(RecipientAddress)
                or nameof(RecipientCity))
            {
                ((AsyncRelayCommand)SaveCommand).RaiseCanExecuteChanged();
            }
        };
    }

    public bool IsEdit => _isEdit;
    public bool IsCreate => !_isEdit;

    public string Title => _isEdit ? "Edit Shipment" : "New Shipment";

    public IReadOnlyList<string> Statuses => StatusOptions;

    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public string? ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }

    public string TrackingNumber { get => _trackingNumber; set => SetProperty(ref _trackingNumber, value); }
    public string WeightKg { get => _weightKg; set => SetProperty(ref _weightKg, value); }
    public string Price { get => _price; set => SetProperty(ref _price, value); }
    public string RecipientName { get => _recipientName; set => SetProperty(ref _recipientName, value); }
    public string RecipientPhone { get => _recipientPhone; set => SetProperty(ref _recipientPhone, value); }
    public string RecipientAddress { get => _recipientAddress; set => SetProperty(ref _recipientAddress, value); }
    public string RecipientCity { get => _recipientCity; set => SetProperty(ref _recipientCity, value); }
    public string Status { get => _status; set => SetProperty(ref _status, value); }

    public string? TrackingNumberError { get => _trackingNumberError; private set => SetProperty(ref _trackingNumberError, value); }
    public string? WeightKgError { get => _weightKgError; private set => SetProperty(ref _weightKgError, value); }
    public string? PriceError { get => _priceError; private set => SetProperty(ref _priceError, value); }
    public string? RecipientNameError { get => _recipientNameError; private set => SetProperty(ref _recipientNameError, value); }
    public string? RecipientPhoneError { get => _recipientPhoneError; private set => SetProperty(ref _recipientPhoneError, value); }
    public string? RecipientAddressError { get => _recipientAddressError; private set => SetProperty(ref _recipientAddressError, value); }
    public string? RecipientCityError { get => _recipientCityError; private set => SetProperty(ref _recipientCityError, value); }
    public string? StatusError { get => _statusError; private set => SetProperty(ref _statusError, value); }

    public AsyncRelayCommand SaveCommand { get; }
    public AsyncRelayCommand CancelCommand { get; }


    private bool CanSave()
        => !string.IsNullOrWhiteSpace(TrackingNumber)
           && !string.IsNullOrWhiteSpace(RecipientName)
           && !string.IsNullOrWhiteSpace(RecipientPhone)
           && !string.IsNullOrWhiteSpace(RecipientAddress)
           && !string.IsNullOrWhiteSpace(RecipientCity)
           && double.TryParse(WeightKg, out var w) && w > 0
           && double.TryParse(Price, out _);

    private ShipmentDraft BuildDraft() => new()
    {
        TrackingNumber = TrackingNumber.Trim(),
        WeightKg = double.TryParse(WeightKg, out var w) ? w : 0,
        Price = double.TryParse(Price, out var p) ? p : 0,
        RecipientName = RecipientName.Trim(),
        RecipientPhone = RecipientPhone.Trim(),
        RecipientAddress = RecipientAddress.Trim(),
        RecipientCity = RecipientCity.Trim(),
        Status = Status,
    };

    private async Task SaveAsync()
    {
        ClearFieldErrors();
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var draft = BuildDraft();
            if (_isEdit && _existing is not null)
            {
                await _data.UpdateShipmentAsync(_existing.TrackingNumber, draft);
                if (!string.Equals(_existing.Status, Status, StringComparison.Ordinal))
                {
                    // Status changes go through the dedicated endpoint; the API
                    // decides whether the role/status transition is allowed.
                    await _data.UpdateStatusAsync(_existing.TrackingNumber, Status);
                }
            }
            else
            {
                await _data.CreateShipmentAsync(draft);
            }

            await GoBackAsync();
        }
        catch (ApiServiceException ex)
        {
            ApplyError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // The create form is a flyout page with nothing to pop, so return to the
    // shipments list; the edit page was pushed and can pop normally.
    private Task GoBackAsync()
        => _isEdit
            ? Shell.Current.Navigation.PopAsync()
            : Shell.Current.GoToAsync("//shipments");

    private void ApplyError(ApiServiceException ex)
    {
        if (ex.StatusCode == 400 && ex.FieldErrors.Count > 0)
        {
            foreach (var (field, message) in ex.FieldErrors)
            {
                switch (field.ToLowerInvariant())
                {
                    case "trackingNumber": TrackingNumberError = message; break;
                    case "weightKg": WeightKgError = message; break;
                    case "price": PriceError = message; break;
                    case "recipientName": RecipientNameError = message; break;
                    case "recipientPhone": RecipientPhoneError = message; break;
                    case "recipientAddress": RecipientAddressError = message; break;
                    case "recipientCity": RecipientCityError = message; break;
                    case "status": StatusError = message; break;
                }
            }
            ErrorMessage = "Please fix the highlighted fields.";
            return;
        }

        // This API's ProblemDetails carries only title/detail (no errors
        // dictionary), so map the detail text onto the matching field.
        if (ex.StatusCode == 400)
        {
            var detail = (ex.Detail ?? string.Empty).ToLowerInvariant();
            var matched = false;
            void Map(string keyword, Action<string> set)
            {
                if (detail.Contains(keyword)) { set(ex.Detail ?? "Invalid value"); matched = true; }
            }
            Map("tracking", m => TrackingNumberError = m);
            Map("weight", m => WeightKgError = m);
            Map("price", m => PriceError = m);
            Map("phone", m => RecipientPhoneError = m);
            Map("recipient name", m => RecipientNameError = m);
            Map("name", m => RecipientNameError ??= m);
            Map("address", m => RecipientAddressError = m);
            Map("city", m => RecipientCityError = m);
            Map("status", m => StatusError = m);
            if (matched)
            {
                ErrorMessage = "Please fix the highlighted fields.";
                return;
            }
        }

        ErrorMessage = ex.StatusCode switch
        {
            401 => "Session expired. Please sign in again.",
            403 => "You don't have permission to save shipments.",
            404 => "Shipment not found.",
            409 => ex.Detail ?? "A shipment with this tracking number already exists.",
            0 => "Can't reach the server. Check your connection and try again.",
            _ => ex.Detail ?? ex.Message,
        };
    }

    private void ClearFieldErrors()
    {
        TrackingNumberError = null;
        WeightKgError = null;
        PriceError = null;
        RecipientNameError = null;
        RecipientPhoneError = null;
        RecipientAddressError = null;
        RecipientCityError = null;
        StatusError = null;
    }
}
