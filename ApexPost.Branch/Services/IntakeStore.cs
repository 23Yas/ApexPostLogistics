using System.Text.Json;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// On-device store for counter intake records (UC2) and the end-of-day
/// report (UC7). The API has no intake endpoint, so records live in
/// AppDataDirectory/intake.json - the documented API gap.
/// </summary>
public sealed class IntakeStore
{
    private static readonly string FilePath =
        Path.Combine(FileSystem.AppDataDirectory, "intake.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly object Gate = new();

    public List<IntakeRecord> LoadAll()
    {
        lock (Gate)
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return [];
                }
                return JsonSerializer.Deserialize<List<IntakeRecord>>(File.ReadAllText(FilePath), JsonOptions) ?? [];
            }
            catch (Exception)
            {
                return [];
            }
        }
    }

    public IntakeRecord Add(IntakeRecord record)
    {
        lock (Gate)
        {
            var all = LoadAll();
            all.Add(record);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(all, JsonOptions));
            return record;
        }
    }

    public List<IntakeRecord> ForToday()
    {
        var today = DateTimeOffset.UtcNow.Date;
        return LoadAll().Where(r => r.ReceivedAtUtc.UtcDateTime.Date == today).ToList();
    }
}
