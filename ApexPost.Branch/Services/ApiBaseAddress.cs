namespace ApexPost.Branch.Services;

/// <summary>
/// Single place for the API base address. Each platform provides its own
/// implementation (see Platforms/{Android,Windows}/ApiBaseAddress.*.cs).
/// </summary>
public static partial class ApiBaseAddress
{
    /// <summary>Base URL the typed client talks to, with a trailing slash.</summary>
    public static string Current => GetPlatformAddress();

    private static partial string GetPlatformAddress();
}
