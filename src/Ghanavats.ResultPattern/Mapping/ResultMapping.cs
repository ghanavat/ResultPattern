using System.Net;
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

        return result.IsSuccess()
            ? CreateSuccess(result)
            : CreateProblem(result, mappingOptions);
    }

    /// <summary>Converts the result to an HTTP result using the specified success response configuration.</summary>
    /// <typeparam name="T">The type of the result value.</typeparam>
    /// <param name="result">The result to convert.</param>
    /// <param name="success">The success response configuration to use when the result is successful.</param>
    /// <param name="mappingOptions">An optional action used to customise problem details when the result is unsuccessful.</param>
    /// <returns>An HTTP result representing either the successful result or a problem response.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="result"/> or <paramref name="success"/> is null.</exception>
    public static IResult ToResult<T>(this Result<T> result, HttpSuccess success, Action<ProblemDetailsOptions>? mappingOptions = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(success);

        return result.IsSuccess()
            ? CreateSuccess(result, success)
            : CreateProblem(result, mappingOptions);
    }

    /// <summary>Wraps the mapped response in a completed value task.</summary>
    public static ValueTask<IResult> ToResultAsync(this Result result) => new(result.ToResult());

    /// <summary>Wraps the configured response in a completed value task.</summary>
    public static ValueTask<IResult> ToResultAsync(this Result result, Action<ProblemDetailsOptions>? mappingOptions)
        => new(result.ToResult(mappingOptions));

    /// <summary>Wraps the mapped response  in a completed value task.</summary>
    public static ValueTask<IResult> ToResultAsync<T>(this Result<T> result) => new(result.ToResult());

    /// <summary>Wraps the configured response in a completed value task.</summary>
    public static ValueTask<IResult> ToResultAsync<T>(this Result<T> result, Action<ProblemDetailsOptions>? mappingOptions)
        => new(result.ToResult(mappingOptions));

    /// <summary>Synchronously maps a typed result to an ASP.NET Core Minimal API result using the specified success response configuration.</summary>
    /// <typeparam name="T">The type of the successful result data.</typeparam>
    /// <param name="result">The typed result to map.</param>
    /// <param name="success">The success response configuration to apply when the result is successful.</param>
    /// <param name="mappingOptions">An optional action used to configure problem details mapping for unsuccessful results.</param>
    /// <returns>A value task containing the mapped Minimal API result.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="result"/> or <paramref name="success"/> is null.</exception>
    public static ValueTask<IResult> ToResultAsync<T>(this Result<T> result, HttpSuccess success, Action<ProblemDetailsOptions>? mappingOptions = null)
    {
        return new ValueTask<IResult>(result.ToResult(success, mappingOptions));
    }

    private static IResult CreateSuccess<T>(Result<T> result, HttpSuccess? success = null)
    {
        if (success is null)
        {
            return Results.Ok(result);
        }

        switch (success.StatusCode)
        {
            case HttpStatusCode.Created:
                if (success.WithData && result.TryGetData(out _))
                {
                    return Results.Created(success.Location, result);
                }
                return Results.Created(success.Location, null);
            case HttpStatusCode.Accepted:
                if (success.WithData && result.TryGetData(out _))
                {
                    return Results.Accepted(EscapeUriCharacters(success.Location), result);
                }
                return Results.Accepted(EscapeUriCharacters(success.Location));
            case HttpStatusCode.NoContent:
                return Results.NoContent();
            default:
                throw new InvalidOperationException();
        }
    }

    private static IResult CreateProblem<T>(Result<T> result, Action<ProblemDetailsOptions>? mappingOptions)
    {
        var problem = ProblemDetailsMapping.Create(result, mappingOptions);
        return problem is ValidationProblemDetails validation
            ? new ProblemDetailsResult<ValidationProblemDetails>(validation)
            : new ProblemDetailsResult<ProblemDetails>(problem);
    }

    private static string? EscapeUriCharacters(Uri? location)
    {
        return location?.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);
    }
}
