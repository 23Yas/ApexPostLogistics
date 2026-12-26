using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Create/edit shipment form. The API stays the final judge: 400
/// field errors are shown beside the matching inputs.</summary>
public sealed partial class ShipmentFormViewModel : ObservableObject, IQueryAttributable
{
    public static readonly string[] StatusOptions =
        ["Created", "PickedUp", "InTransit", "OutForDelivery", "Delivered", "Failed"];

    private readonly IShipmentDataService _data;
    private ShipmentDetails? _existing;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string _trackingNumber = string.Empty;

    [ObservableProperty]
    private string _weightKg = string.Empty;

    [ObservableProperty]
    private string _price = string.Empty;

    [ObservableProperty]
    private string _recipientName = string.Empty;

    [ObservableProperty]
    private string _recipientPhone = string.Empty;

    [ObservableProperty]
    private string _recipientAddress = string.Empty;

    [ObservableProperty]
    private string _recipientCity = string.Empty;

    [ObservableProperty]
    private string _status = "Created";

    [ObservableProperty]
    private string? _trackingNumberError;

    [ObservableProperty]
    private string? _weightKgError;

    [ObservableProperty]
    private string? _priceError;

    [ObservableProperty]
    private string? _recipientNameError;

    [ObservableProperty]
    private string? _recipientPhoneError;

    [ObservableProperty]
    private string? _recipientAddressError;

    [ObservableProperty]
    private string? _recipientCityError;

    [ObservableProperty]
    private string? _statusError;

    public ShipmentFormViewModel(IShipmentDataService data)
    {
        _data = data;
    }

    public bool IsEdit => _existing is not null;
    public bool IsCreate => _existing is null;

    public string Title => IsEdit ? "Edit Shipment" : "New Shipment";

    public IReadOnlyList<string> Statuses => StatusOptions;

    /// <summary>
    /// Route query parameters:
    ///   new-shipment?trackingNumber=APX-...   (prefill, e.g. from scanner)
    ///   shipment-edit?trackingNumber=...      (load existing shipment)
    /// </summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var isEditRoute = query.ContainsKey("edit") || Shell.Current.CurrentState.Location.OriginalString.Contains("shipment-edit");

        if (query.TryGetValue("trackingNumber", out var tn) && tn is string tracking && !string.IsNullOrWhiteSpace(tracking))
        {
            if (isEditRoute)
            {
                _ = LoadForEditAsync(tracking);
            }
            else
            {
                TrackingNumber = tracking; // prefill for create
            }
        }
    }

    private async Task LoadForEditAsync(string trackingNumber)
    {
        IsBusy = true;
        try
        {
            var existing = await _data.GetShipmentAsync(trackingNumber);
            _existing = existing;
            OnPropertyChanged(nameof(IsEdit));
            OnPropertyChanged(nameof(IsCreate));
            OnPropertyChanged(nameof(Title));

            TrackingNumber = existing.TrackingNumber;
            WeightKg = existing.WeightKg.ToString("0.##");
            Price = existing.Price.ToString("0.##");
            RecipientName = existing.RecipientName;
            RecipientPhone = existing.RecipientPhone;
            RecipientAddress = existing.RecipientAddress;
            RecipientCity = existing.RecipientCity;
            Status = existing.Status;
        }
        catch (ApiServiceException ex)
        {
            ErrorMessage = ex.Detail ?? ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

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

    // Re-evaluate CanExecute whenever any field changes.
    partial void OnTrackingNumberChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnWeightKgChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnPriceChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnRecipientNameChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnRecipientPhoneChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnRecipientAddressChanged(string value) => SaveCommand.NotifyCanExecuteChanged();
    partial void OnRecipientCityChanged(string value) => SaveCommand.NotifyCanExecuteChanged();

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        ClearFieldErrors();
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var draft = BuildDraft();
            if (IsEdit && _existing is not null)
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

    [RelayCommand]
    private async Task CancelAsync() => await GoBackAsync();

    // The create form is a flyout page with nothing to pop, so return to the
    // shipments list; the edit page was pushed and can pop normally.
    private Task GoBackAsync()
        => IsEdit
            ? Shell.Current.Navigation.PopAsync()
            : Shell.Current.GoToAsync("//shipments");

    private void ClearFieldErrors()
    {
        TrackingNumberError = WeightKgError = PriceError = null;
        RecipientNameError = RecipientPhoneError = RecipientAddressError = RecipientCityError = StatusError = null;
    }

    private void ApplyError(ApiServiceException ex)
    {
        if (ex.StatusCode == 400 && ex.FieldErrors.Count > 0)
        {
            foreach (var (field, message) in ex.FieldErrors)
            {
                switch (field.ToLowerInvariant())
                {
                    case "trackingnumber": TrackingNumberError = message; break;
                    case "weightkg": WeightKgError = message; break;
                    case "price": PriceError = message; break;
                    case "recipientname": RecipientNameError = message; break;
                    case "recipientphone": RecipientPhoneError = message; break;
                    case "recipientaddress": RecipientAddressError = message; break;
                    case "recipientcity": RecipientCityError = message; break;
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
}
