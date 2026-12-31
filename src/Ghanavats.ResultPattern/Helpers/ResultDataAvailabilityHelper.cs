namespace Ghanavats.ResultPattern.Helpers;

internal static class ResultDataAvailabilityHelper
{
    public static Result<T>? GetResponseBody<T>(Result<T> result, bool withData)
    {
        return withData && result.TryGetData(out _) ? result : null;
    }
}
