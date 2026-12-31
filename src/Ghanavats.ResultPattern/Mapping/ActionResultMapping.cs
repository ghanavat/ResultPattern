using System.Net;
using Ghanavats.ResultPattern.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ghanavats.ResultPattern.Mapping;

/// <summary>Maps service results to ASP.NET Core controller responses.</summary>
public static class ActionResultMapping
{
    /// <summary>Returns the success envelope or a problem response.</summary>
    public static IActionResult ToActionResult(this Result result, ControllerBase controller)
        => result.ToActionResult<Result>(controller);

    /// <summary>Returns the success envelope or a problem response.</summary>
    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller)
        => result.ToActionResult(controller, null);

    /// <summary>Configures problem details for this response only. Success skips the callback.</summary>
    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller,
        Action<ProblemDetailsOptions>? mappingOptions)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(controller);

        return result.IsSuccess()
            ? CreateSuccess(result, controller)
            : CreateProblem(result, controller, mappingOptions);
    }

    /// <summary>Converts the result to an HTTP action result using the specified success response mapping or problem details mapping.</summary>
    /// <typeparam name="T">The type of the value contained in the result.</typeparam>
    /// <param name="result">The result to convert.</param>
    /// <param name="controller">The controller used to create the action result.</param>
    /// <param name="success">The success response configuration used when the result is successful.</param>
    /// <param name="mappingOptions">Optional configuration for mapping a failed result to problem details.</param>
    /// <returns>An action result representing either the successful result or a problem response.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="result"/>, <paramref name="controller"/>, or <paramref name="success"/> is null.</exception>
    public static IActionResult ToActionResult<T>(this Result<T> result,
        ControllerBase controller,
        HttpSuccess success,
        Action<ProblemDetailsOptions>? mappingOptions = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(success);

        return result.IsSuccess()
            ? CreateSuccess(result, controller, success)
            : CreateProblem(result, controller, mappingOptions);
    }

    /// <summary>Wraps the mapped response in a completed value task.</summary>
    public static ValueTask<IActionResult> ToActionResultAsync(this Result result, ControllerBase controller)
        => new(result.ToActionResult(controller));

    /// <summary>Wraps the mapped response in a completed value task.</summary>
    public static ValueTask<IActionResult> ToActionResultAsync<T>(this Result<T> result, ControllerBase controller)
        => new(result.ToActionResult(controller));

    /// <summary>Wraps the configured response in a completed value task.</summary>
    public static ValueTask<IActionResult> ToActionResultAsync<T>(this Result<T> result, ControllerBase controller,
        Action<ProblemDetailsOptions>? mappingOptions)
        => new(result.ToActionResult(controller, mappingOptions));

    /// <summary>Synchronously returns the success response configured by the specified HTTP success mapping, or a problem response for a failed result.</summary>
    /// <typeparam name="T">The type of the result data.</typeparam>
    /// <param name="result">The result to convert to an ASP.NET Core action result.</param>
    /// <param name="controller">The controller used to create the action result.</param>
    /// <param name="success">The success response mapping to apply when the result is successful.</param>
    /// <param name="mappingOptions">An optional action used to customise problem details mapping for failed results.</param>
    /// <returns>A value task containing the mapped action result.</returns>
    public static ValueTask<IActionResult> ToActionResultAsync<T>(this Result<T> result,
        ControllerBase controller,
        HttpSuccess success,
        Action<ProblemDetailsOptions>? mappingOptions = null)
    {
        return new ValueTask<IActionResult>(result.ToActionResult(controller, success, mappingOptions));
    }

    private static IActionResult CreateSuccess<T>(Result<T> result, ControllerBase controller, HttpSuccess? success = null)
    {
        if (success is null)
        {
            return controller.Ok(result);
        }

        var availableData = ResultDataAvailabilityHelper.GetResponseBody(result, success.WithData);

        switch (success.StatusCode)
        {
            case HttpStatusCode.Created:
                return controller.Created(success.Location, availableData);
            case HttpStatusCode.Accepted:
                return success.Location is not null
                    ? controller.Accepted(success.Location, availableData)
                    : controller.Accepted(availableData);
            case HttpStatusCode.NoContent:
                return controller.NoContent();
            default:
                throw new InvalidOperationException();
        }
    }

    private static IActionResult CreateProblem<T>(Result<T> result, ControllerBase controller, Action<ProblemDetailsOptions>? mappingOptions)
    {
        var problem = ProblemDetailsMapping.Create(result, mappingOptions);
        if (controller.HttpContext is { } context)
            ProblemDetailsMapping.AddRequestDetails(problem, context);

        return problem.Status switch
        {
            StatusCodes.Status400BadRequest => controller.BadRequest(problem),
            StatusCodes.Status404NotFound => controller.NotFound(problem),
            _ => controller.StatusCode(problem.Status!.Value, problem)
        };
    }
}
