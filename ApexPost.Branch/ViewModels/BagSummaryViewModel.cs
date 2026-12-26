using ApexPost.Branch.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>UC3 summary page: receives the DispatchBag complex object via
/// ShellNavigationQueryParameters (Part B / decision D6).</summary>
public sealed partial class BagSummaryViewModel : ObservableObject, IQueryAttributable
{
    [ObservableProperty]
    private DispatchBag? _bag;

    public string Title => Bag is null ? "Bag summary" : $"Bag summary - {Bag.Items.Count} parcels";
    public string DurationText => Bag is null ? string.Empty : $"{Bag.Duration.Minutes}m {Bag.Duration.Seconds}s";
    public string StatsText => Bag is null ? string.Empty
        : $"{Bag.Items.Count} parcels • {Bag.DuplicatesRejected} duplicates rejected • limit {Bag.Limit}";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("Bag", out var bag) && bag is DispatchBag dispatchBag)
        {
            Bag = dispatchBag;
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(DurationText));
            OnPropertyChanged(nameof(StatsText));
        }
    }

    [RelayCommand]
    private async Task DoneAsync() => await Shell.Current.GoToAsync("..", true);
}
