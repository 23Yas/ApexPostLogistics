using ApexPost.Courier.Offline;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ApexPost.UnitTests;

/// <summary>
/// Regression tests for Week 6 security fixes SEC-010/012/013/014.
/// File-content assertions guard config/markup that scanners flag but unit
/// tests cannot otherwise reach.
/// </summary>
public class SecurityFixRegressionTests
{
    private static string RepoFile(params string[] parts)
    {
        // bin/Debug/net10.0 -> repo root is four levels up.
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        return File.ReadAllText(Path.Combine(new[] { root }.Concat(parts).ToArray()));
    }

    [Fact]
    public void AdminIndex_HasSRIIntegrityAndCrossOrigin()
    {
        var html = RepoFile("ApexPost.Admin.Client", "wwwroot", "index.html");
        Assert.Contains("integrity=\"sha384-", html);
        Assert.Contains("crossorigin=\"anonymous\"", html);
    }

    [Fact]
    public void AndroidManifest_DisablesCleartextAndBackup()
    {
        var manifest = RepoFile("ApexPost.Courier", "Platforms", "Android", "AndroidManifest.xml");
        Assert.Contains("android:usesCleartextTraffic=\"false\"", manifest);
        Assert.Contains("android:allowBackup=\"false\"", manifest);
    }

    [Fact]
    public async Task FakeShipmentUploader_ReturnsValidResults()
    {
        var uploader = new FakeShipmentUploader(NullLogger<FakeShipmentUploader>.Instance);
        var scan = new ShipmentScan { Id = Guid.NewGuid() };

        var results = new List<UploadResult>();
        for (var i = 0; i < 50; i++)
        {
            results.Add(await uploader.UploadScanAsync(scan));
        }

        Assert.All(results, r => Assert.NotNull(r));
        // Crypto RNG should produce both outcomes across 50 simulated calls.
        Assert.Contains(results, r => r.Success);
        Assert.Contains(results, r => !r.Success);
    }
}
