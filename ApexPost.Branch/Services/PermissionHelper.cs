using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Services;

/// <summary>Shared permission-denied messaging + Open Settings action (UC permissions).</summary>
public static class PermissionHelper
{
    /// <summary>Returns the user-facing message for a denied permission.</summary>
    public static string DeniedMessage(string feature)
        => $"{feature} permission was denied. Enable it in Settings to use this feature.";

    /// <summary>True when the OS will not prompt again (denied permanently).</summary>
    public static async Task<bool> IsPermanentlyDeniedAsync<TPermission>()
        where TPermission : Permissions.BasePermission, new()
    {
        var status = await Permissions.CheckStatusAsync<TPermission>();
        return status == PermissionStatus.Denied;
    }

    /// <summary>Opens the app's OS settings page.</summary>
    public static void OpenSettings() => AppInfo.Current.ShowSettingsUI();
}
