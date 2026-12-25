using Ghanavats.ResultPattern.Constants;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Extensions;
using Ghanavats.ResultPattern.ProblemDetailsHandlers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ghanavats.ResultPattern.Mapping;

internal static class ProblemDetailsMapping
{
    internal static ProblemDetails Create<T>(Result<T> result, Action<ProblemDetailsOptions>? configure)
    {
        var problem = result.Status switch
        {
            ResultStatus.Invalid => new ValidationProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = ProblemDetailsConstants.ValidationTitle,
                Detail = ProblemDetailsConstants.ValidationDetail,
                Errors = result.ValidationErrorsByField?.CopyValidationErrors() ?? new Dictionary<string, string[]>()
            },
            ResultStatus.NotFound => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = ProblemDetailsConstants.NotFoundTitle,
                Detail = ProblemDetailsConstants.NotFoundDetail
            },
            ResultStatus.Error => new ProblemDetails
            {
                Status = GetErrorStatusCode(result.Kind),
                Title = $"{result.Kind ?? ErrorKind.Unknown}. {ProblemDetailsConstants.ErrorTitle}",
                Detail = result.ErrorMessages[0]
            },
            _ => throw new ArgumentOutOfRangeException(nameof(result), "Expected a failure result.")
        };

        if (configure is not null)
        {
            var options = new ProblemDetailsOptions();
            configure(options);
            problem.Type = options.TypeOverride;
        }

        problem.Type ??= ProblemDetailsTypeResolver.Resolve(result.Status, result.Kind);
        return problem;
    }

    // A Minimal API result receives its HttpContext only when the endpoint executes it.
    internal static void AddRequestDetails(ProblemDetails problem, HttpContext context)
    {
        problem.Instance = context.Request.Path;
        problem.Extensions["traceId"] = context.TraceIdentifier;
    }

    private static int GetErrorStatusCode(ErrorKind? kind) => kind switch
    {
        ErrorKind.Conflict or ErrorKind.BusinessRule => StatusCodes.Status409Conflict,
        ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        ErrorKind.RateLimited => StatusCodes.Status429TooManyRequests,
        ErrorKind.Timeout => StatusCodes.Status504GatewayTimeout,
        ErrorKind.DependencyFailure => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status500InternalServerError
    };
}
