using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>UC2 counter intake: photo, condition, notes, GPS. Record stays on
/// device (IntakeStore); a scan is uploaded to the API best-effort.</summary>
public sealed partial class IntakeViewModel : ObservableObject, IQueryAttributable
{
    private static readonly string[] Conditions = ["Good", "Damaged", "Wet", "Opened"];

    private readonly IShipmentDataService _data;

    [ObservableProperty]
    private string _trackingNumber = string.Empty;

    [ObservableProperty]
    private string _selectedCondition = "Good";

    [ObservableProperty]
    private string _notes = string.Empty;

    [ObservableProperty]
    private string? _photoPath;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string _locationText = "Location not captured";

    [ObservableProperty]
    private double? _latitude;

    [ObservableProperty]
    private double? _longitude;

    [ObservableProperty]
    private double? _accuracy;

    private Location? _location;
    private bool _saved;

    public IntakeViewModel(IShipmentDataService data)
    {
        _data = data;
    }

    public IReadOnlyList<string> ConditionOptions => Conditions;
    public bool HasPhoto => !string.IsNullOrEmpty(PhotoPath);

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("trackingNumber", out var tn) && tn is string s)
        {
            TrackingNumber = s;
        }
        // Returned from scanner?purpose=intake via ".."
        if (query.TryGetValue("scanResult", out var sr) && sr is string scanned)
        {
            TrackingNumber = scanned;
        }
    }

    [RelayCommand]
    private async Task ScanAsync()
        => await Shell.Current.GoToAsync("scanner?purpose=intake");

    partial void OnPhotoPathChanged(string? value) => OnPropertyChanged(nameof(HasPhoto));

    [RelayCommand]
    private async Task TakePhotoAsync()
    {
        try
        {
            var status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                StatusMessage = PermissionHelper.DeniedMessage("camera");
                return;
            }

            if (!MediaPicker.Default.IsCaptureSupported)
            {
                StatusMessage = "Camera not available on this device.";
                return;
            }

            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo is null)
            {
                return;
            }

            // Copy into app storage so the record survives cache cleanup.
            var dir = Path.Combine(FileSystem.AppDataDirectory, "intake-photos");
            Directory.CreateDirectory(dir);
            var target = Path.Combine(dir, $"{Guid.NewGuid():N}.jpg");
            await using (var src = await photo.OpenReadAsync())
            await using (var dst = File.Create(target))
            {
                await src.CopyToAsync(dst);
            }
            PhotoPath = target;
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Photo failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private void RemovePhoto() => PhotoPath = null;

    [RelayCommand]
    private async Task CaptureLocationAsync()
    {
        try
        {
            var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                StatusMessage = PermissionHelper.DeniedMessage("location");
                return;
            }

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(15));
            _location = await Geolocation.GetLocationAsync(request, cts.Token);
            if (_location is null)
            {
                StatusMessage = "No GPS fix within 15s. Try again or enter manually.";
                return;
            }

            Latitude = _location.Latitude;
            Longitude = _location.Longitude;
            Accuracy = _location.Accuracy;
            LocationText = $"{_location.Latitude:0.####}°, {_location.Longitude:0.####}° (±{_location.Accuracy ?? 0:0} m)";
            StatusMessage = null;
        }
        catch (Exception ex) when (ex is FeatureNotSupportedException or PermissionException)
        {
            StatusMessage = "Location is not available on this device.";
        }
        catch (Exception)
        {
            StatusMessage = "Couldn't get a location fix. Check GPS is on.";
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(TrackingNumber))
        {
            StatusMessage = "Enter or scan a tracking number first.";
            return;
        }

        IsBusy = true;
        StatusMessage = null;
        try
        {
            var record = new IntakeRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                TrackingNumber = TrackingNumber.Trim().ToUpperInvariant(),
                Condition = SelectedCondition,
                Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
                PhotoPath = PhotoPath,
                Latitude = Latitude,
                Longitude = Longitude,
                AccuracyMeters = Accuracy,
            };
            App.Intake.Add(record);

            // Best-effort API upload; on-device record is the source of truth.
            var loc = _location is not null
                ? $"{_location.Latitude:0.####},{_location.Longitude:0.####}"
                : "unknown";
            var uploaded = await _data.AddIntakeScanAsync(record.TrackingNumber, loc,
                $"Intake: {record.Condition}" + (record.Notes is null ? "" : $" - {record.Notes}"));

            _saved = true;
            StatusMessage = uploaded
                ? "Received - saved on device and scan uploaded."
                : "Received - saved on device (scan upload not permitted).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Save failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DoneAsync()
    {
        if (_saved)
        {
            await Shell.Current.GoToAsync("..", true);
        }
        else
        {
            await Shell.Current.GoToAsync("..", true);
        }
    }
}
