using System.Diagnostics;
using System.Security.Claims;
using Microsoft.Extensions.Hosting;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Api.Observability;

/// <summary>
/// Adds safe, low-cardinality context to every log event:
/// machine name, hosting environment, the W3C trace/correlation id and — only —
/// the staff/courier identifiers that are already part of the authenticated
/// principal. Emails, names, tokens and request bodies are never added here.
/// </summary>
public sealed class ApexPostLogEnricher : ILogEventEnricher
{
    /// <summary>Property names used across the logging pipeline.</summary>
    public const string CorrelationIdProperty = "CorrelationId";
    public const string EnvironmentProperty = "Environment";
    public const string MachineNameProperty = "MachineName";
    public const string StaffIdProperty = "StaffId";
    public const string CourierIdProperty = "CourierId";
    public const string PartnerKeyPresentProperty = "PartnerApiKeyPresent";

    private readonly IHostEnvironment _environment;
    private readonly IServiceProvider? _services;

    public ApexPostLogEnricher(IHostEnvironment environment, IServiceProvider? services = null)
    {
        _environment = environment;
        _services = services;
    }

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(EnvironmentProperty, _environment.EnvironmentName));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(MachineNameProperty, Environment.MachineName));

        // Resolved lazily per event: IHttpContextAccessor is scoped to the
        // request and the provider may not be fully built at configure time.
        var httpContext = _services?.GetService<IHttpContextAccessor>()?.HttpContext;
        if (httpContext is null)
        {
            // Outside a request (startup, hosted services): fall back to the ambient trace id.
            var traceId = Activity.Current?.TraceId.ToString();
            if (!string.IsNullOrEmpty(traceId))
            {
                logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(CorrelationIdProperty, traceId));
            }
            return;
        }

        // W3C trace id first (matches traceparent), then the ASP.NET Core trace identifier.
        var correlationId = Activity.Current?.TraceId.ToString();
        if (string.IsNullOrEmpty(correlationId) || correlationId == "00000000000000000000000000000000")
        {
            correlationId = httpContext.TraceIdentifier;
        }

        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(CorrelationIdProperty, correlationId));

        // Safe identifiers only: staff/courier GUIDs and codes are operational data,
        // unlike emails, names or tokens which are deliberately not logged.
        var staffId = httpContext.User.FindFirst("staffId")?.Value;
        if (!string.IsNullOrEmpty(staffId))
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(StaffIdProperty, staffId));
        }

        var courierId = httpContext.User.FindFirst("courierId")?.Value;
        if (!string.IsNullOrEmpty(courierId))
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(CourierIdProperty, courierId));
        }

        // Record only the presence of the partner key - never the key itself.
        var keyPresent = !string.IsNullOrEmpty(httpContext.Request.Headers["X-Api-Key"].FirstOrDefault());
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(PartnerKeyPresentProperty, keyPresent));
    }
}
