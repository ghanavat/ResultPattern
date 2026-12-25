using Ghanavats.ResultPattern.Mapping;
using Ghanavats.ResultPattern.ProblemDetailsHandlers;
using Ghanavats.ResultPattern.Tests.DummyData;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shouldly;

namespace Ghanavats.ResultPattern.Tests.MappingTests;

public class ProblemDetailsOptionsTests
{
    private const string CustomType = "https://example.com/problems/user";

    [Fact]
    public async Task Type_override_applies_to_one_mapping_only()
    {
        var result = Result.Error("Failure");
        var controller = new DummyController();
        var minimal = await result.ToResultAsync(options => options.WithType(CustomType));
        var mvc = result.ToActionResult(controller, options => options.WithType(CustomType));

        Problem(minimal).Type.ShouldBe(CustomType);
        mvc.ShouldBeOfType<ObjectResult>().Value.ShouldBeOfType<ProblemDetails>().Type.ShouldBe(CustomType);
        Problem(result.ToResult()).Type.ShouldBe("https://datatracker.ietf.org/doc/html/rfc9110#section-15.6.1");
    }

    [Fact]
    public async Task Typed_not_found_can_override_the_default_type()
    {
        var result = Result<int>.NotFound();
        var minimal = await result.ToResultAsync(options => options.WithType(CustomType));
        var mvc = await result.ToActionResultAsync(new DummyController(), options => options.WithType(CustomType));

        Problem(minimal).Type.ShouldBe(CustomType);
        mvc.ShouldBeOfType<NotFoundObjectResult>().Value.ShouldBeOfType<ProblemDetails>().Type.ShouldBe(CustomType);
        Problem(result.WithProblemType(CustomType)).Type.ShouldBe(CustomType);
    }

    [Fact]
    public void Validation_override_preserves_the_errors()
    {
        var result = Result.Invalid(new Dictionary<string, string[]> { ["Email"] = ["Required"] });
        var mvc = result.ToActionResult(new DummyController(), options => options.TypeOverride = CustomType);
        var minimal = result.ToResult(options => options.WithType(CustomType));

        foreach (var problem in new[]
        {
            Problem(minimal),
            Problem(result.WithProblemType(CustomType)),
            mvc.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBeOfType<ValidationProblemDetails>()
        })
        {
            problem.Type.ShouldBe(CustomType);
            problem.ShouldBeOfType<ValidationProblemDetails>().Errors["Email"].Single().ShouldBe("Required");
        }
    }

    [Fact]
    public void Success_skips_the_options_callback()
    {
        var result = Result.Success();
        result.ToResult(_ => throw new InvalidOperationException());
        result.ToActionResult(new DummyController(), _ => throw new InvalidOperationException());
        Should.Throw<ArgumentOutOfRangeException>(() => result.WithProblemType(CustomType));
    }

    [Fact]
    public void Empty_options_keep_the_default_type_and_blank_overrides_are_rejected()
    {
        var result = Result.NotFound();
        Problem(result.ToResult(_ => { })).Type.ShouldBe(Problem(result.ToResult()).Type);
        Should.Throw<ArgumentException>(() => result.ToResult(options => options.WithType(" ")));
        Should.Throw<ArgumentException>(() => result.ToResult(options => options.TypeOverride = ""));
    }

    private static ProblemDetails Problem(IResult result) =>
        result.ShouldBeAssignableTo<IValueHttpResult>().Value.ShouldBeAssignableTo<ProblemDetails>()!;
}
