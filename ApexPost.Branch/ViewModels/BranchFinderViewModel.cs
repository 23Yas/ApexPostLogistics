using System.Collections.ObjectModel;
using System.Text.Json;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>UC6 nearest branch finder: branches.json + GPS, sorted by distance.</summary>
public sealed partial class BranchFinderViewModel : ObservableObject
{
    private const string BranchesAsset = "branches.json";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string? _selectedBranchName;

    public ObservableCollection<BranchLocation> Branches { get; } = [];

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        StatusMessage = "Locating you...";
        try
        {
            var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                StatusMessage = PermissionHelper.DeniedMessage("location");
                LoadBranchesWithoutDistance();
                return;
            }

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(15));
            var here = await Geolocation.GetLocationAsync(request, cts.Token);
            if (here is null)
            {
                StatusMessage = "No GPS fix - showing branches unsorted.";
                LoadBranchesWithoutDistance();
                return;
            }

            var branches = await LoadBranchesAsync();
            foreach (var b in branches)
            {
                var meters = Location.CalculateDistance(here, new Location(b.Latitude, b.Longitude), DistanceUnits.Kilometers) * 1000;
                b.DistanceMeters = meters;
                b.DistanceText = meters < 1000 ? $"{meters:0} m" : $"{meters / 1000:0.0} km";
            }

            Branches.Clear();
            foreach (var b in branches.OrderBy(b => b.DistanceMeters))
            {
                Branches.Add(b);
            }
            StatusMessage = $"{Branches.Count} branches sorted by distance.";
        }
        catch (FeatureNotSupportedException)
        {
            StatusMessage = "Location is not available on this device.";
            LoadBranchesWithoutDistance();
        }
        catch (Exception)
        {
            StatusMessage = "Couldn't get a location fix.";
            LoadBranchesWithoutDistance();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void LoadBranchesWithoutDistance()
    {
        Branches.Clear();
        foreach (var b in LoadBranchesAsync().GetAwaiter().GetResult())
        {
            b.DistanceText = "—";
            Branches.Add(b);
        }
    }

    private static async Task<List<BranchLocation>> LoadBranchesAsync()
    {
        await using var stream = await FileSystem.OpenAppPackageFileAsync(BranchesAsset);
        return await JsonSerializer.DeserializeAsync<List<BranchLocation>>(stream)
            ?? [];
    }

    [RelayCommand]
    private void SelectBranch(object? parameter)
    {
        if (parameter is BranchLocation branch)
        {
            SelectedBranchName = branch.Name;
        }
    }
}
