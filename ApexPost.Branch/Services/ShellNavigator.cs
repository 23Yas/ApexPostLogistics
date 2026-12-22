namespace ApexPost.Branch.Services;

/// <summary>
/// Shell navigation helper used by ViewModel commands. Absolute routes match
/// the FlyoutItem routes exactly ("//dashboard", "//shipments", "//settings").
/// </summary>
public static class ShellNavigator
{
    /// <summary>Navigates to a tab route unless it is already active.</summary>
    public static async Task GoToTabAsync(string route)
    {
        var current = Shell.Current?.CurrentState?.Location.OriginalString ?? string.Empty;
        var target = $"//{route}";
        if (current.Equals(target, StringComparison.OrdinalIgnoreCase)
            || current.EndsWith($"/{route}", StringComparison.OrdinalIgnoreCase))
        {
            return; // already on this route - don't navigate again
        }

        if (Shell.Current is null)
        {
            return;
        }

        await Shell.Current.GoToAsync(target);
    }
}
