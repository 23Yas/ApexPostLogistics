namespace ApexPost.Branch.Services;

public static partial class ApiBaseAddress
{
    // Windows uses the API's https launch profile on the dev machine.
    private static partial string GetPlatformAddress() => "https://localhost:7145/";
}
