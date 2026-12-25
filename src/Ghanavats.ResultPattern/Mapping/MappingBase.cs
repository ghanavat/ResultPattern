using System.ComponentModel;
using Ghanavats.ResultPattern.Constants;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Extensions;
using Ghanavats.ResultPattern.Helpers;
using Ghanavats.ResultPattern.ProblemDetailsHandlers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ghanavats.ResultPattern.Mapping;

[EditorBrowsable(EditorBrowsableState.Never)]
internal static class MappingBase
{
    internal static IActionResult ToActionResultBase(this Result result, ControllerBase controller)
    {
        var statusCode = StatusCodesMapper.MapStatusCode(result);

        switch (result.Status)
        {
            case ResultStatus.Ok:
                return controller.Ok(result);
            case ResultStatus.Error:
                var problemDetailsForError = ProblemDetailsBuilder
                    .Build($"{result.Kind.ToString()}. ProblemDetailsConstants.ErrorTitle",
                        result.ErrorMessages.ToList()[0],
                        statusCode, result.Kind.GetDefaultProblemDetailsTypeUri());

                problemDetailsForError.Extensions["traceId"] = controller.HttpContext.TraceIdentifier;
                problemDetailsForError.Instance = controller.HttpContext.Request.Path;

                return controller.StatusCode(statusCode, problemDetailsForError);
            case ResultStatus.NotFound:
                var problemDetailsForNotFound = ProblemDetailsBuilder
                    .Build(ProblemDetailsConstants.NotFoundTitle,
                        ProblemDetailsConstants.NotFoundDetail,
                        statusCode);

                problemDetailsForNotFound.Extensions["traceId"] = controller.HttpContext.TraceIdentifier;
                problemDetailsForNotFound.Instance = controller.HttpContext.Request.Path;

                return controller.NotFound(problemDetailsForNotFound);
            case ResultStatus.Invalid:
                var validationProblemDetails = ProblemDetailsBuilder
                    .Build(result.ValidationErrorsByField.ToCustomDictionary(), 
                        statusCode, result.Status.GetProblemDetailsTypeUri());

                validationProblemDetails.Instance = controller.HttpContext.Request.Path.Value;
                validationProblemDetails.Status = statusCode;

                return controller.BadRequest(validationProblemDetails);
            default:
                return controller.StatusCode(statusCode);
        }
    }

    internal static IActionResult ToActionResultBase<T>(this Result<T> result, ControllerBase controller)
    {
        var statusCode = StatusCodesMapper.MapStatusCode(result);

        switch (result.Status)
        {
            case ResultStatus.Ok:
                return controller.Ok(result);
            case ResultStatus.Error:
                var problemDetailsForError = ProblemDetailsBuilder
                    .Build($"{result.Kind.ToString()}. {ProblemDetailsConstants.ErrorTitle}",
                        result.ErrorMessages.ToList()[0],
                        statusCode, result.Kind.GetDefaultProblemDetailsTypeUri());

                problemDetailsForError.Extensions["traceId"] = controller.HttpContext.TraceIdentifier;
                problemDetailsForError.Instance = controller.HttpContext.Request.Path;

                return controller.StatusCode(statusCode, problemDetailsForError);
            case ResultStatus.NotFound:
                var problemDetailsForNotFound = ProblemDetailsBuilder
                    .Build(ProblemDetailsConstants.NotFoundTitle,
                        ProblemDetailsConstants.NotFoundDetail,
                        statusCode);

                problemDetailsForNotFound.Extensions["traceId"] = controller.HttpContext.TraceIdentifier;
                problemDetailsForNotFound.Instance = controller.HttpContext.Request.Path;

                return controller.NotFound(problemDetailsForNotFound);
            case ResultStatus.Invalid:
                var validationProblemDetails = ProblemDetailsBuilder
                    .Build(result.ValidationErrorsByField.ToCustomDictionary(),
                        statusCode, result.Status.GetProblemDetailsTypeUri());

                validationProblemDetails.Instance = controller.HttpContext.Request.Path.Value;
                validationProblemDetails.Status = statusCode;

                return controller.BadRequest(validationProblemDetails);
            default:
                return controller.StatusCode(statusCode);
        }
    }

    internal static IResult ToResultBase<T>(this Result<T> result)
    {
        var statusCode = StatusCodesMapper.MapStatusCode(result);

        switch (result.Status)
        {
            case ResultStatus.Ok:
                return Results.Ok(result);
            case ResultStatus.Error:
                return new ProblemDetailsFactory<ProblemDetails>(statusCode,
                    ProblemDetailsBuilder
                        .Build($"{result.Kind.ToString()}. {ProblemDetailsConstants.ErrorTitle}",
                            result.ErrorMessages.ToList()[0],
                            statusCode, result.Kind.GetDefaultProblemDetailsTypeUri()));
            case ResultStatus.NotFound:
                return new ProblemDetailsFactory<ProblemDetails>(statusCode,
                    ProblemDetailsBuilder
                        .Build(ProblemDetailsConstants.NotFoundTitle,
                            ProblemDetailsConstants.NotFoundDetail,
                            statusCode, result.Kind.GetDefaultProblemDetailsTypeUri()));
            case ResultStatus.Invalid:
                return new ProblemDetailsFactory<ValidationProblemDetails>(statusCode,
                    ProblemDetailsBuilder.Build(result.ValidationErrorsByField.ToCustomDictionary(),
                        statusCode, result.Status.GetProblemDetailsTypeUri()));
            default:
                return Results.Problem();
        }
    }
}
