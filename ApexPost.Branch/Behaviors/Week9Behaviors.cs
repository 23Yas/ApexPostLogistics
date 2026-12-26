using System.Text.RegularExpressions;

namespace ApexPost.Branch.Behaviors;

/// <summary>
/// Entry behavior: upper-cases text and only allows APX- followed by 8 digits.
/// Sets the visual "invalid" state (red background tint) while the
/// partial text doesn't match the pattern.
/// </summary>
public sealed class TrackingNumberBehavior : Behavior<Entry>
{
    private static readonly Regex Pattern = new(@"^APX-\d{0,8}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private bool _suppress;

    protected override void OnAttachedTo(Entry entry)
    {
        base.OnAttachedTo(entry);
        entry.TextChanged += OnTextChanged;
    }

    protected override void OnDetachingFrom(Entry entry)
    {
        entry.TextChanged -= OnTextChanged;
        base.OnDetachingFrom(entry);
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not Entry entry || _suppress || e.NewTextValue is null)
        {
            return;
        }

        var candidate = e.NewTextValue.ToUpperInvariant();
        var sanitized = Pattern.IsMatch(candidate) ? candidate : Sanitize(candidate);

        if (!string.Equals(sanitized, e.NewTextValue, StringComparison.Ordinal))
        {
            _suppress = true;
            entry.Text = sanitized;
            _suppress = false;
        }

        entry.BackgroundColor = IsValid(sanitized) || sanitized.Length == 0
            ? Colors.Transparent
            : Color.FromArgb("#FDECEA");
    }

    private static string Sanitize(string text)
    {
        // Keep only characters that can appear in a valid tracking number.
        var sb = new System.Text.StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (char.IsDigit(c) || c is 'A' or 'P' or 'X' or '-')
            {
                sb.Append(c);
            }
        }
        var result = sb.ToString();
        return result.StartsWith("APX-", StringComparison.OrdinalIgnoreCase)
            ? result
            : "APX-" + result.TrimStart('A', 'P', 'X', '-');
    }

    private static bool IsValid(string text) => Regex.IsMatch(text, @"^APX-\d{8}$", RegexOptions.IgnoreCase);
}

/// <summary>
/// Entry behavior: clamps numeric input to a min/max range and marks the field
/// invalid (red stroke) while the value is out of range or unparseable.
/// </summary>
public sealed class NumericRangeBehavior : Behavior<Entry>
{
    public static readonly BindableProperty MinimumProperty =
        BindableProperty.Create(nameof(Minimum), typeof(double), typeof(NumericRangeBehavior), double.MinValue);
    public static readonly BindableProperty MaximumProperty =
        BindableProperty.Create(nameof(Maximum), typeof(double), typeof(NumericRangeBehavior), double.MaxValue);

    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    protected override void OnAttachedTo(Entry entry)
    {
        base.OnAttachedTo(entry);
        entry.Keyboard = Keyboard.Numeric;
        entry.TextChanged += OnTextChanged;
    }

    protected override void OnDetachingFrom(Entry entry)
    {
        entry.TextChanged -= OnTextChanged;
        base.OnDetachingFrom(entry);
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not Entry entry || string.IsNullOrEmpty(e.NewTextValue))
        {
            return;
        }

        var valid = double.TryParse(e.NewTextValue, out var value)
            && value >= Minimum && value <= Maximum;
        entry.BackgroundColor = valid ? Colors.Transparent : Color.FromArgb("#FDECEA");
    }
}
