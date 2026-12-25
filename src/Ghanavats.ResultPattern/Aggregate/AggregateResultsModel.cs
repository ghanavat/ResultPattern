using Ghanavats.ResultPattern.Enums;

namespace Ghanavats.ResultPattern.Aggregate;

/// <summary>
/// A group of errors or validation failures returned by <see cref="Result.Aggregate(Result[])"/>.
/// </summary>
public record AggregateResultsModel
{
    /// <summary>
    /// The status shared by the results in this group.
    /// </summary>
    public ResultStatus Status { get; init; }

    /// <summary>
    /// Error messages in input order. Empty for validation failures.
    /// </summary>
    public IReadOnlyCollection<string?> Messages { get; init; } = [];

    /// <summary>
    /// Field names and validation messages in input order. Repeated fields remain separate.
    /// Empty for errors.
    /// </summary>
    public IReadOnlyCollection<KeyValuePair<string, string[]>> ValidationErrorsPair { get; init; } = [];
}
