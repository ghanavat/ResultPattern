namespace Ghanavats.ResultPattern.Mapping;

/// <summary>Overrides the default problem type for one HTTP response.</summary>
public sealed class ProblemDetailsOptions
{
    private string? _typeOverride;

    /// <summary>The problem type URI. Leave unset to use the default for this failure.</summary>
    public string? TypeOverride
    {
        get => _typeOverride;
        set
        {
            if (value is not null)
                ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _typeOverride = value;
        }
    }

    /// <summary>Uses the supplied URI as the problem type.</summary>
    public ProblemDetailsOptions WithType(string uri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uri);
        TypeOverride = uri;
        return this;
    }
}
