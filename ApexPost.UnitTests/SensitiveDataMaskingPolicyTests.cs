// AI-assisted draft (see COPILOT-LOG.md) - reviewed and kept.
namespace ApexPost.UnitTests;

using ApexPost.Api.DTOs;
using ApexPost.Api.DTOs.Auth;
using ApexPost.Api.Observability;
using ApexPost.Core.Domain;
using Serilog;
using Serilog.Core;
using Serilog.Events;

/// <summary>
/// Proves that credentials, tokens, API keys and PII never reach a Serilog sink,
/// whether they arrive as destructured objects ({@Request}) or as plain
/// message-template parameters ({Password}, {Token}, {Email}).
/// </summary>
public sealed class SensitiveDataMaskingPolicyTests
{
    private const string SecretPassword = "Sup3rSecret!Passw0rd";
    private const string SecretToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.dozjgNryP4J3jVmNHl0w5N_XgL0n3I9PlfUPjzTHs6U";
    private const string SecretEmail = "courier.person@example.com";

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new();
        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    private static (CollectingSink Sink, ILogger Logger) CreateLogger()
    {
        var sink = new CollectingSink();
        var logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .Enrich.With<SensitivePropertyMaskingEnricher>()
            .Destructure.With<SensitiveDataMaskingPolicy>()
            .WriteTo.Sink(sink)
            .CreateLogger();
        return (sink, logger);
    }

    private static string Rendered(CollectingSink sink)
    {
        var evt = Assert.Single(sink.Events);
        return evt.RenderMessage();
    }

    private static object? Scalar(LogEvent evt, string name) =>
        ((ScalarValue)evt.Properties[name]).Value;

    [Fact]
    public void Destructured_LoginRequest_Password_And_Email_Are_Masked()
    {
        var (sink, logger) = CreateLogger();

        logger.Information("Staff login attempt {@Request}", new LoginRequest
        {
            Email = SecretEmail,
            Password = SecretPassword
        });

        var rendered = Rendered(sink);
        Assert.DoesNotContain(SecretPassword, rendered);
        Assert.DoesNotContain(SecretEmail, rendered);
        Assert.Contains(SensitiveDataMaskingPolicy.Mask, rendered);
    }

    [Fact]
    public void Destructured_LoginResponse_AccessToken_Is_Masked()
    {
        var (sink, logger) = CreateLogger();

        logger.Information("Token issued {@Response}", new LoginResponse { AccessToken = SecretToken });

        var rendered = Rendered(sink);
        Assert.DoesNotContain(SecretToken, rendered);
        Assert.Contains(SensitiveDataMaskingPolicy.Mask, rendered);
    }

    [Fact]
    public void Destructured_ScanUploadDto_Keeps_Safe_CourierId_Visible()
    {
        var (sink, logger) = CreateLogger();

        logger.Information("Scan batch {@Request}", new ScanUploadRequest
        {
            Scans =
            {
                new ShipmentScanDto
                {
                    Id = Guid.NewGuid(),
                    TrackingNumber = "APX-00000001",
                    ScanType = ApexPost.Api.DTOs.ScanType.Pickup,
                    CourierId = "courier-042",
                    Location = "Depot A",
                    ScannedAtUtc = DateTimeOffset.UtcNow
                }
            }
        });

        var rendered = Rendered(sink);
        // Operational identifiers stay visible for correlation; only PII/secrets mask.
        Assert.Contains("courier-042", rendered);
        Assert.Contains("APX-00000001", rendered);
    }

    [Fact]
    public void Template_Parameters_Password_Token_And_Email_Are_Masked()
    {
        var (sink, logger) = CreateLogger();

        // Plain (non-destructured) parameters: the masking enricher must still
        // rewrite them because their names match the sensitive-name rules.
        logger.Information("Login {Email} password={Password} token={Token}",
            SecretEmail, SecretPassword, SecretToken);

        var evt = Assert.Single(sink.Events);
        Assert.Equal(SensitiveDataMaskingPolicy.Mask, Scalar(evt, "Password"));
        Assert.Equal(SensitiveDataMaskingPolicy.Mask, Scalar(evt, "Token"));
        Assert.Equal(SensitiveDataMaskingPolicy.Mask, Scalar(evt, "Email"));
        Assert.DoesNotContain(SecretPassword, evt.RenderMessage());
        Assert.DoesNotContain(SecretToken, evt.RenderMessage());
        Assert.DoesNotContain(SecretEmail, evt.RenderMessage());
    }

    [Fact]
    public void NonSensitive_Parameters_Are_Not_Masked()
    {
        var (sink, logger) = CreateLogger();

        logger.Information("Shipment {TrackingNumber} status={Status} elapsed={ElapsedMs}ms",
            "APX-00000042", "InTransit", 12);

        var evt = Assert.Single(sink.Events);
        Assert.Equal("APX-00000042", Scalar(evt, "TrackingNumber"));
        Assert.Equal("InTransit", Scalar(evt, "Status"));
        Assert.Equal(12, Assert.IsType<int>(Scalar(evt, "ElapsedMs")));
        Assert.Contains("APX-00000042", evt.RenderMessage());
    }

    [Fact]
    public void Staff_PasswordHash_Is_Masked_When_Destructured()
    {
        var (sink, logger) = CreateLogger();

        logger.Information("Staff record {@Staff}", new Staff
        {
            Name = "Test User",
            Email = SecretEmail,
            PasswordHash = "pbkdf2$fakehashvalue",
            HomeBranch = new BranchCode("BR-001")
        });

        var rendered = Rendered(sink);
        Assert.DoesNotContain("pbkdf2$fakehashvalue", rendered);
        Assert.DoesNotContain(SecretEmail, rendered);
        // Safe operational fields survive destructuring.
        Assert.Contains("BR-001", rendered);
    }
}
