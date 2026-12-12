using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Api.Observability;

/// <summary>
/// Second line of defence for secrets: the destructuring policy only sees values
/// logged with <c>@</c> (destructured) or nested inside destructured objects.
/// Plain message-template parameters such as <c>{Password}</c> or <c>{Token}</c>
/// arrive as scalar properties, so this enricher rewrites any top-level log
/// property whose NAME matches the sensitive-name rules to <c>***MASKED***</c>.
/// Register it AFTER other enrichers so it also covers enriched properties.
/// </summary>
public sealed class SensitivePropertyMaskingEnricher : ILogEventEnricher
{
    // Operational properties added by our own enrichers/middleware that must stay
    // visible even though their names happen to contain a sensitive fragment
    // (e.g. "PartnerApiKeyPresent" contains "apikey" but is only a boolean).
    private static readonly HashSet<string> SafePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CorrelationId", "Environment", "MachineName", "StaffId", "CourierId",
        "PartnerApiKeyPresent", "SourceContext", "TraceId", "SpanId", "RequestId",
        "ParentId", "Elapsed", "ElapsedMs", "StatusCode", "RequestMethod",
        "RequestPath", "RequestHost"
    };

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        // Snapshot the names first - we mutate the property bag while iterating.
        foreach (var name in logEvent.Properties.Keys.ToList())
        {
            if (SafePropertyNames.Contains(name) ||
                !SensitiveDataMaskingPolicy.IsSensitiveName(name))
            {
                continue;
            }

            var existing = logEvent.Properties[name];
            // Already masked by the destructuring policy or a previous pass.
            if (existing is ScalarValue { Value: string s } && s == SensitiveDataMaskingPolicy.Mask)
            {
                continue;
            }

            logEvent.RemovePropertyIfPresent(name);
            logEvent.AddPropertyIfAbsent(
                propertyFactory.CreateProperty(name, SensitiveDataMaskingPolicy.Mask));
        }
    }
}
