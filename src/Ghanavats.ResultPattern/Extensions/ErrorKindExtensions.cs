using Ghanavats.ResultPattern.Attributes;
using Ghanavats.ResultPattern.Enums;

namespace Ghanavats.ResultPattern.Extensions;

internal static class ErrorKindExtensions
{
    internal static string? GetDefaultProblemDetailsTypeUri(this ErrorKind? errorKind)
    {
        if (errorKind is null)
        {
            return null;
        }

        var field = errorKind.GetType().GetField(errorKind.ToString()
                                                 ?? throw new InvalidOperationException());
        var attr = field?
            .GetCustomAttributes(typeof(ProblemDetailsTypeAttribute), false)
            .FirstOrDefault() as ProblemDetailsTypeAttribute;

        var problemDetailsTypeUri = attr?.ProblemDetailsType;
        return string.IsNullOrWhiteSpace(problemDetailsTypeUri) ? null : problemDetailsTypeUri;
    }
}
