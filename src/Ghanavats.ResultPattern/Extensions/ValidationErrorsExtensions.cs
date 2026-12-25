namespace Ghanavats.ResultPattern.Extensions;

internal static class ValidationErrorsExtensions
{
    internal static Dictionary<string, string[]> CopyValidationErrors(
        this IEnumerable<KeyValuePair<string, string[]>> errors)
        => errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal);
}
