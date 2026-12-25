using Ghanavats.ResultPattern.Helpers;
using Ghanavats.ResultPattern.ProblemDetailsHandlers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ghanavats.ResultPattern.Mapping;

/// <summary>Maps service results to ASP.NET Core Minimal API responses.</summary>
public static class ResultMapping
{
    /// <summary>Returns the success envelope or a problem response.</summary>
    public static IResult ToResult(this Result result) => result.ToResult<Result>();

    /// <summary>Returns the success envelope or a problem response.</summary>
    public static IResult ToResult<T>(this Result<T> result) => result.ToResult(null);

    /// <summary>Configures problem details for this response only. Success skips the callback.</summary>
    public static IResult ToResult<T>(this Result<T> result, Action<ProblemDetailsOptions>? mappingOptions)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess())
            return Results.Ok(result);

        var problem = ProblemDetailsMapping.Create(result, mappingOptions);
        return problem is ValidationProblemDetails validation
            ? new ProblemDetailsResult<ValidationProblemDetails>(validation)
            : new ProblemDetailsResult<ProblemDetails>(problem);
    }

    /// <summary>Wraps the mapped response in a completed value task.</summary>
    public static ValueTask<IResult> ToResultAsync(this Result result) => new(result.ToResult());

    /// <summary>Wraps the configured response in a completed value task.</summary>
    public static ValueTask<IResult> ToResultAsync(this Result result, Action<ProblemDetailsOptions> mappingOptions)
        => new(result.ToResult(mappingOptions));

    /// <summary>Wraps the mapped response  in a completed value task.</summary>
    public static ValueTask<IResult> ToResultAsync<T>(this Result<T> result) => new(result.ToResult());

    /// <summary>Wraps the configured response in a completed value task.</summary>
    public static ValueTask<IResult> ToResultAsync<T>(this Result<T> result, Action<ProblemDetailsOptions> mappingOptions)
        => new(result.ToResult(mappingOptions));
}
