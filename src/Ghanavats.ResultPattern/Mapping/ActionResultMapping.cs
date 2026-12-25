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

        if (result.IsSuccess())
            return controller.Ok(result);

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

    /// <summary>Wraps the mapped response in a completed value task.</summary>
    public static ValueTask<IActionResult> ToActionResultAsync(this Result result, ControllerBase controller)
        => new(result.ToActionResult(controller));

    /// <summary>Wraps the mapped response in a completed value task.</summary>
    public static ValueTask<IActionResult> ToActionResultAsync<T>(this Result<T> result, ControllerBase controller)
        => new(result.ToActionResult(controller));

    /// <summary>Wraps the configured response in a completed value task.</summary>
    public static ValueTask<IActionResult> ToActionResultAsync<T>(this Result<T> result, ControllerBase controller,
        Action<ProblemDetailsOptions> mappingOptions)
        => new(result.ToActionResult(controller, mappingOptions));
}
