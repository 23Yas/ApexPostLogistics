namespace ApexPost.Branch.Services;

public static partial class ApiBaseAddress
{
    // Dev convenience: uses the API's http launch profile already running on
    // this machine (https://localhost:7145 is not always up). Dev-only.
    private static partial string GetPlatformAddress() => "http://localhost:5254/";
}
