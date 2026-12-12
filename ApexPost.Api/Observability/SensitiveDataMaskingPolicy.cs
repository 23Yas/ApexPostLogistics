using System.Collections;
using System.Reflection;
using Serilog.Capturing;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Api.Observability;

/// <summary>
/// Destructuring policy that masks sensitive values before they reach any sink.
/// Any object property whose name matches a credential or PII token (password,
/// token, secret, api key, authorization header, e-mail, phone, address, ...)
/// is rendered as <c>***MASKED***</c>. Everything else is destructured normally,
/// so safe identifiers such as CourierId/StaffId remain visible for correlation.
/// </summary>
public sealed class SensitiveDataMaskingPolicy : IDestructuringPolicy
{
    /// <summary>Replacement rendered in place of any sensitive value.</summary>
    public const string Mask = "***MASKED***";

    // Substring matches (OrdinalIgnoreCase) against property names. "PasswordHash"
    // is covered by "password"; "AccessToken" by "token"; "X-Api-Key" style names by "key".
    private static readonly string[] SensitiveNameFragments =
    [
        "password", "passwd", "secret", "token", "apikey", "api_key", "api-key",
        "authorization", "credential", "privatekey", "connectionstring", "connstring",
        "ssn", "creditcard", "cardnumber", "cvv", "cvc", "pin", "salt",
        // NOTE: a bare "name" fragment is deliberately absent - it would also mask
        // safe operational properties such as MachineName. Specific PII name
        // variants are listed instead.
        "email", "phone", "mobile", "address", "recipientname", "firstname", "lastname",
        "fullname", "username", "staffname", "couriername", "contactname",
        "dateofbirth", "dob", "signature"
    ];

    private static readonly Type[] SimpleTypes =
    [
        typeof(string), typeof(decimal), typeof(DateTime), typeof(DateTimeOffset),
        typeof(DateOnly), typeof(TimeOnly), typeof(Guid), typeof(TimeSpan), typeof(Uri)
    ];

    public bool TryDestructure(
        object value,
        ILogEventPropertyValueFactory propertyValueFactory,
        out LogEventPropertyValue? result)
    {
        result = null;

        if (value is null)
        {
            return false;
        }

        var type = value.GetType();

        // Only inspect reference/complex objects; primitives, strings, enums and
        // collections are handled by the default destructurer.
        if (type.IsPrimitive || type.IsEnum || SimpleTypes.Contains(type) ||
            value is string || value is IEnumerable)
        {
            return false;
        }

        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        if (properties.Length == 0)
        {
            return false;
        }

        // Fast path: nothing sensitive on this type -> let the default policy handle it.
        var sensitiveProperties = properties
            .Where(p => IsSensitiveName(p.Name))
            .ToHashSet();
        if (sensitiveProperties.Count == 0)
        {
            return false;
        }

        var structure = new List<LogEventProperty>(properties.Length);
        foreach (var property in properties)
        {
            object? propertyValue;
            try
            {
                propertyValue = property.GetValue(value);
            }
            catch
            {
                continue; // unreadable property (e.g. throwing getter) is skipped, not fatal
            }

            if (propertyValue is null)
            {
                continue;
            }

            LogEventPropertyValue rendered;
            if (sensitiveProperties.Contains(property))
            {
                rendered = new ScalarValue(Mask);
            }
            else
            {
                rendered = propertyValueFactory.CreatePropertyValue(propertyValue, destructureObjects: true);
            }

            structure.Add(new LogEventProperty(property.Name, rendered));
        }

        result = new StructureValue(structure);
        return true;
    }

    /// <summary>
    /// True when a property/parameter name looks like it carries credentials or PII.
    /// Shared with <see cref="SensitivePropertyMaskingEnricher"/> so destructured
    /// objects and plain message-template properties are masked by the same rules.
    /// </summary>
    public static bool IsSensitiveName(string name)
    {
        foreach (var fragment in SensitiveNameFragments)
        {
            if (name.Contains(fragment, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
