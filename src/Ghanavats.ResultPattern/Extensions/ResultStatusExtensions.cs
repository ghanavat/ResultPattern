using Ghanavats.ResultPattern.Attributes;
using Ghanavats.ResultPattern.Enums;

namespace Ghanavats.ResultPattern.Extensions;

internal static class ResultStatusExtensions
{
    internal static string GetProblemDetailsTypeUri(this ResultStatus resultStatus)
    {
        var field = resultStatus.GetType().GetField(resultStatus.ToString()
                                                    ?? throw new InvalidOperationException());
        var attr = field?
            .GetCustomAttributes(typeof(ProblemDetailsTypeAttribute), false)
            .FirstOrDefault() as ProblemDetailsTypeAttribute;

        var problemDetailsTypeUri = attr?.ProblemDetailsType;
        return string.IsNullOrWhiteSpace(problemDetailsTypeUri) ? string.Empty : problemDetailsTypeUri;
    }
}
