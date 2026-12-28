using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// UC5 CSV bulk import: pick a .csv, preview valid/invalid rows grouped, then
/// create the valid rows through the API with progress, per-row results and a
/// Cancel button (CancellationTokenSource; the API stays the final judge).
/// </summary>
public sealed partial class CsvImportViewModel : ObservableObject
{
    public const int MaxRows = 200;

    private static readonly Regex TrackingPattern = new(@"^APX-\d{8}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly IShipmentDataService _data;
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    private string _fileName = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    private bool _isImporting;

    [ObservableProperty]
    private int _progressCurrent;

    [ObservableProperty]
    private int _progressTotal;

    [ObservableProperty]
    private string _progressText = string.Empty;

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValidHeader))]
    [NotifyPropertyChangedFor(nameof(InvalidHeader))]
    [NotifyPropertyChangedFor(nameof(HasRows))]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    private List<CsvRow> _validRows = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRows))]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    private List<CsvRow> _invalidRows = [];

    /// <summary>Grouped rows for the CollectionView: valid first, then invalid.</summary>
    [ObservableProperty]
    private List<CsvRowGroup> _groups = [];

    public CsvImportViewModel(IShipmentDataService data)
    {
        _data = data;
    }

    public string ValidHeader => $"Valid rows ({ValidRows.Count})";
    public string InvalidHeader => $"Invalid rows ({InvalidRows.Count})";
    public bool HasRows => ValidRows.Count + InvalidRows.Count > 0;

    [RelayCommand]
    private async Task PickFileAsync()
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select shipments CSV",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    [DevicePlatform.Android] = ["text/comma-separated-values", "text/csv", "application/vnd.ms-excel"],
                    [DevicePlatform.WinUI] = [".csv"],
                    [DevicePlatform.macOS] = [".csv"],
                }),
            });

            if (result is null)
            {
                return;
            }

            FileName = result.FileName;
            await using var stream = await result.OpenReadAsync();
            using var reader = new StreamReader(stream);
            var lines = new List<string>();
            while (await reader.ReadLineAsync() is { } line)
            {
                lines.Add(line);
            }
            ParseCsv(lines);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not read file: {ex.Message}";
        }
    }

    private void ParseCsv(List<string> lines)
    {
        ValidRows = [];
        InvalidRows = [];

        // Expected header: trackingNumber,weightKg,price,recipientName,recipientPhone,recipientAddress,recipientCity,status
        foreach (var (line, index) in lines.Skip(1).Select((l, i) => (l, i + 2)))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }
            if (ValidRows.Count + InvalidRows.Count >= MaxRows)
            {
                StatusMessage = $"Only the first {MaxRows} rows are imported.";
                break;
            }

            var cols = line.Split(',').Select(c => c.Trim().Trim('"')).ToArray();
            var row = new CsvRow
            {
                LineNumber = index,
                TrackingNumber = cols.ElementAtOrDefault(0) ?? string.Empty,
                WeightKg = double.TryParse(cols.ElementAtOrDefault(1), out var w) ? w : 0,
                Price = double.TryParse(cols.ElementAtOrDefault(2), out var p) ? p : 0,
                RecipientName = cols.ElementAtOrDefault(3) ?? string.Empty,
                RecipientPhone = cols.ElementAtOrDefault(4) ?? string.Empty,
                RecipientAddress = cols.ElementAtOrDefault(5) ?? string.Empty,
                RecipientCity = cols.ElementAtOrDefault(6) ?? string.Empty,
                Status = cols.ElementAtOrDefault(7) is { Length: > 0 } st ? st : "Created",
            };

            row.Error = Validate(row);
            row.IsValid = row.Error is null;
            (row.IsValid ? ValidRows : InvalidRows).Add(row);
        }

        OnPropertyChanged(nameof(ValidHeader));
        OnPropertyChanged(nameof(InvalidHeader));
        OnPropertyChanged(nameof(HasRows));
        Groups = BuildGroups();
        StatusMessage = $"Parsed {ValidRows.Count + InvalidRows.Count} rows: {ValidRows.Count} valid, {InvalidRows.Count} invalid.";
    }

    private List<CsvRowGroup> BuildGroups()
    {
        var groups = new List<CsvRowGroup>();
        if (ValidRows.Count > 0)
        {
            var g = new CsvRowGroup { Header = $"Valid ({ValidRows.Count})" };
            g.AddRange(ValidRows);
            groups.Add(g);
        }
        if (InvalidRows.Count > 0)
        {
            var g = new CsvRowGroup { Header = $"Invalid ({InvalidRows.Count})" };
            g.AddRange(InvalidRows);
            groups.Add(g);
        }
        return groups;
    }

    private static string? Validate(CsvRow row)
    {
        if (!TrackingPattern.IsMatch(row.TrackingNumber))
        {
            return "Tracking number must match APX-########";
        }
        if (row.WeightKg is < 0.1 or > 70)
        {
            return "Weight must be between 0.1 and 70 kg";
        }
        if (row.Price < 0)
        {
            return "Price cannot be negative";
        }
        if (string.IsNullOrWhiteSpace(row.RecipientName))
        {
            return "Recipient name is required";
        }
        if (string.IsNullOrWhiteSpace(row.RecipientPhone))
        {
            return "Recipient phone is required";
        }
        if (string.IsNullOrWhiteSpace(row.RecipientAddress))
        {
            return "Recipient address is required";
        }
        if (string.IsNullOrWhiteSpace(row.RecipientCity))
        {
            return "Recipient city is required";
        }
        return null;
    }

    private bool CanImport() => ValidRows.Count > 0 && !IsImporting;

    [RelayCommand(CanExecute = nameof(CanImport), AllowConcurrentExecutions = false)]
    private async Task ImportAsync()
    {
        if (ValidRows.Count == 0)
        {
            StatusMessage = "No valid rows to import.";
            return;
        }

        _cts = new CancellationTokenSource();
        IsImporting = true;
        IsBusy = true;
        ProgressTotal = ValidRows.Count;
        ProgressCurrent = 0;
        ProgressText = $"0 of {ValidRows.Count} imported";
        StatusMessage = "Importing...";

        var created = 0;
        var failed = 0;
        try
        {
            foreach (var row in ValidRows)
            {
                _cts.Token.ThrowIfCancellationRequested();
                try
                {
                    await _data.CreateShipmentAsync(row.ToDraft(), _cts.Token);
                    row.Result = "Created";
                    created++;
                }
                catch (ApiServiceException ex)
                {
                    // Keep going on row errors (decision D5): 400/409 shown per row.
                    row.Result = ex.StatusCode == 409 ? "Duplicate (409)" : $"Failed ({ex.StatusCode})";
                    row.Error = ex.Detail ?? ex.Message;
                    failed++;
                }
                ProgressCurrent++;
                Progress = ProgressTotal == 0 ? 0 : (double)ProgressCurrent / ProgressTotal;
                ProgressText = $"{ProgressCurrent} of {ProgressTotal} imported";
            }
            StatusMessage = $"Done: {created} created, {failed} failed, {InvalidRows.Count} skipped.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = $"Cancelled after {created} created, {failed} failed.";
        }
        finally
        {
            IsImporting = false;
            IsBusy = false;
            _cts.Dispose();
            _cts = null;
        }
    }

    [RelayCommand]
    private void CancelImport() => _cts?.Cancel();
}
