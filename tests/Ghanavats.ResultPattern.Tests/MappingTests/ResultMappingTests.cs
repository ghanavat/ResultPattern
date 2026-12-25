using FluentValidation.Results;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Mapping;
using Ghanavats.ResultPattern.Tests.DummyData;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Shouldly;

namespace Ghanavats.ResultPattern.Tests.MappingTests;

public class ResultMappingTests
{
    private const string Rfc = "https://datatracker.ietf.org/doc/html/rfc9110#";

    private readonly DummyController _controller = new()
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                Request = { Path = "/users" },
                TraceIdentifier = "request-1"
            }
        }
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Success_preserves_the_original_envelope(bool useAsync)
    {
        var result = Result.Success();
        var minimal = useAsync ? await result.ToResultAsync() : result.ToResult();
        var mvc = useAsync ? await result.ToActionResultAsync(_controller) : result.ToActionResult(_controller);

        minimal.ShouldBeOfType<Ok<Result<Result>>>().Value.ShouldBeSameAs(result);
        mvc.ShouldBeOfType<OkObjectResult>().Value.ShouldBeSameAs(result);
        result.Data.ShouldBeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Typed_success_preserves_the_payload_and_message(bool useAsync)
    {
        var result = Result<string>.Success("Data", "Saved");
        var minimal = useAsync ? await result.ToResultAsync() : result.ToResult();
        var mvc = useAsync ? await result.ToActionResultAsync(_controller) : result.ToActionResult(_controller);

        minimal.ShouldBeOfType<Ok<Result<string>>>().Value.ShouldBeSameAs(result);
        mvc.ShouldBeOfType<OkObjectResult>().Value.ShouldBeSameAs(result);
        result.Data.ShouldBe("Data");
        result.SuccessMessage.ShouldBe("Saved");
    }

    public static TheoryData<ErrorKind, int, string> ErrorCases => new()
    {
        { ErrorKind.Unknown, 500, Rfc + "section-15.6.1" },
        { ErrorKind.Conflict, 409, Rfc + "section-15.5.10" },
        { ErrorKind.BusinessRule, 409, Rfc + "section-15.5.10" },
        { ErrorKind.Unauthorized, 401, Rfc + "section-15.5.2" },
        { ErrorKind.Forbidden, 403, Rfc + "section-15.5.4" },
        { ErrorKind.RateLimited, 429, "https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Status/429" },
        { ErrorKind.Timeout, 504, Rfc + "name-504-gateway-timeout" },
        { ErrorKind.DependencyFailure, 502, Rfc + "section-15.6.3" },
    };

    [Theory]
    [MemberData(nameof(ErrorCases))]
    public async Task Error_kind_determines_status_and_problem_type(ErrorKind kind, int status, string type)
    {
        var result = Result.Error("Failed", kind);
        var typed = Result<string>.Error("Failed", kind);

        Check(result.ToResult(), result.ToActionResult(_controller));
        Check(await result.ToResultAsync(), await result.ToActionResultAsync(_controller));
        Check(typed.ToResult(), typed.ToActionResult(_controller));
        Check(await typed.ToResultAsync(), await typed.ToActionResultAsync(_controller));

        void Check(IResult minimal, IActionResult mvc)
        {
            AssertProblem<ProblemDetails>(minimal, mvc.ShouldBeOfType<ObjectResult>(), status,
                type, $"{kind}. There has been a problem with your request.", "Failed");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NotFound_returns_a_404_problem(bool useAsync)
    {
        var result = Result.NotFound();
        var typed = Result<string>.NotFound();

        Check(useAsync ? await result.ToResultAsync() : result.ToResult(),
            useAsync ? await result.ToActionResultAsync(_controller) : result.ToActionResult(_controller));
        Check(useAsync ? await typed.ToResultAsync() : typed.ToResult(),
            useAsync ? await typed.ToActionResultAsync(_controller) : typed.ToActionResult(_controller));

        static void Check(IResult minimal, IActionResult mvc)
        {
            AssertProblem<ProblemDetails>(minimal, mvc.ShouldBeOfType<NotFoundObjectResult>(), 404,
                Rfc + "section-15.5.5", "Not found.", "The requested resource was not found.");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Invalid_returns_field_errors_as_a_validation_problem(bool useAsync)
    {
        var validation = new ValidationResult([new ValidationFailure("Name", "Required")]);
        var result = Result.Invalid(validation);
        var typed = Result<string>.Invalid(validation);

        Check(useAsync ? await result.ToResultAsync() : result.ToResult(),
            useAsync ? await result.ToActionResultAsync(_controller) : result.ToActionResult(_controller));
        Check(useAsync ? await typed.ToResultAsync() : typed.ToResult(),
            useAsync ? await typed.ToActionResultAsync(_controller) : typed.ToActionResult(_controller));

        static void Check(IResult minimal, IActionResult mvc)
        {
            AssertProblem<ValidationProblemDetails>(minimal, mvc.ShouldBeOfType<BadRequestObjectResult>(), 400,
                Rfc + "section-15.5.1", "One or more validation errors occurred.",
                "Your request is invalid. See the 'errors' property for details.",
                problem => problem.Errors["Name"].Single().ShouldBe("Required"));
        }
    }

    private static void AssertProblem<TProblem>(IResult minimal, ObjectResult mvc, int status,
        string type, string title, string detail, Action<TProblem>? check = null) where TProblem : ProblemDetails
    {
        minimal.ShouldBeAssignableTo<IStatusCodeHttpResult>().StatusCode.ShouldBe(status);
        minimal.ShouldBeAssignableTo<IContentTypeHttpResult>().ContentType.ShouldBe("application/problem+json");
        mvc.StatusCode.ShouldBe(status);

        var minimalProblem = minimal.ShouldBeAssignableTo<IValueHttpResult<TProblem>>().Value.ShouldBeOfType<TProblem>();
        var mvcProblem = mvc.Value.ShouldBeOfType<TProblem>();
        mvcProblem.Instance.ShouldBe("/users");
        mvcProblem.Extensions["traceId"].ShouldBe("request-1");

        foreach (var problem in new[] { minimalProblem, mvcProblem })
        {
            problem.Status.ShouldBe(status);
            problem.Type.ShouldBe(type);
            problem.Title.ShouldBe(title);
            problem.Detail.ShouldBe(detail);
            check?.Invoke(problem);
        }
    }
}
