namespace Ghanavats.ResultPattern.Extensions;

internal static class ValidationErrorsExtensions
{
    internal static Dictionary<string, string[]> ToCustomDictionary(this
            IReadOnlyDictionary<string, string[]>? dictionary)
    {
        return dictionary != null
               && dictionary.Any()
            ? dictionary.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
            : new Dictionary<string, string[]>(StringComparer.Ordinal);
    }
}
