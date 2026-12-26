using System.Collections.ObjectModel;
using System.Text;
using ApexPost.Branch.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>UC7 end-of-day report: today's intake records, summary by
/// condition, CSV export via the Toolkit FileSaver.</summary>
public sealed partial class DayReportViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _summaryText = string.Empty;

    public ObservableCollection<IntakeRecord> Records { get; } = [];

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            Records.Clear();
            foreach (var r in App.Intake.ForToday().OrderByDescending(r => r.ReceivedAtUtc))
            {
                Records.Add(r);
            }

            var byCondition = Records.GroupBy(r => r.Condition)
                .Select(g => $"{g.Key}: {g.Count()}");
            var withPhoto = Records.Count(r => r.HasPhoto);
            SummaryText = $"{Records.Count} intake records today • {withPhoto} with photos • "
                + string.Join(" • ", byCondition.DefaultIfEmpty("none"));
            StatusMessage = Records.Count == 0 ? "No intake records today." : string.Empty;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (Records.Count == 0)
        {
            StatusMessage = "Nothing to export.";
            return;
        }

        IsBusy = true;
        StatusMessage = "Saving CSV...";
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("receivedAtUtc,trackingNumber,condition,notes,latitude,longitude,accuracyMeters,hasPhoto");
            foreach (var r in Records)
            {
                sb.AppendLine(string.Join(',',
                    r.ReceivedAtUtc.ToString("O"),
                    r.TrackingNumber,
                    r.Condition,
                    $"\"{r.Notes?.Replace("\"", "\"\"") ?? string.Empty}\"",
                    r.Latitude?.ToString("0.#####") ?? string.Empty,
                    r.Longitude?.ToString("0.#####") ?? string.Empty,
                    r.AccuracyMeters?.ToString("0.#") ?? string.Empty,
                    r.HasPhoto ? "yes" : "no"));
            }

            var fileName = $"apexpost-intake-{DateTime.Now:yyyyMMdd}.csv";
            var result = await CommunityToolkit.Maui.Storage.FileSaver.Default.SaveAsync(
                fileName, new MemoryStream(Encoding.UTF8.GetBytes(sb.ToString())));

            StatusMessage = result.IsSuccessful
                ? $"Saved {fileName}"
                : "Save was cancelled or failed.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
