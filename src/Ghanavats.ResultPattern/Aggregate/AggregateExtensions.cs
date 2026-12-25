using Ghanavats.ResultPattern.Enums;

namespace Ghanavats.ResultPattern.Aggregate;

public static class AggregateExtensions
{
    internal static IReadOnlyCollection<AggregateResultsModel> AggregateResults(this IEnumerable<Result> results)
    {
        return results
            .Where(result => result.Status is ResultStatus.Error or ResultStatus.Invalid)
            .GroupBy(result => result.Status)
            .Select(group => new AggregateResultsModel
            {
                Status = group.Key,
                Messages = group.SelectMany(result => result.ErrorMessages).ToList().AsReadOnly(),
                ValidationErrorsPair = group
                    .SelectMany(result => result.ValidationErrorsByField?.AsEnumerable() ?? [])
                    .ToList().AsReadOnly()
            })
            .ToList().AsReadOnly();
    }
}
