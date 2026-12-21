namespace ApexPost.Branch.Services;

public static partial class ApiBaseAddress
{
    // Android emulator reaches the dev machine through 10.0.2.2 and does not
    // trust the dev certificate, so the API's http launch profile is used.
    private static partial string GetPlatformAddress() => "http://10.0.2.2:5254/";
}
