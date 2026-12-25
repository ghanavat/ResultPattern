using System.Text.Json;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Mapping;
using Ghanavats.ResultPattern.Tests.DummyData;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Ghanavats.ResultPattern.Tests.MappingTests;

public class HttpResponseTests
{
    [Fact]
    public async Task Success_returns_only_the_payload_and_success_message()
    {
        var result = Result<int>.Success(42, "Saved");

        var body = await ExecuteBothAsync(result.ToResult(), result.ToActionResult, 200);

        body.EnumerateObject().Count().ShouldBe(2);
        body.GetProperty("data").GetInt32().ShouldBe(42);
        body.GetProperty("successMessage").GetString().ShouldBe("Saved");
    }

    [Fact]
    public async Task Success_without_a_payload_keeps_the_same_envelope()
    {
        var result = Result.Success();

        var body = await ExecuteBothAsync(result.ToResult(), result.ToActionResult, 200);

        body.EnumerateObject().Count().ShouldBe(2);
        body.GetProperty("data").ValueKind.ShouldBe(JsonValueKind.Null);
        body.GetProperty("successMessage").GetString().ShouldBe(string.Empty);
    }

    [Theory]
    [MemberData(nameof(ResultMappingTests.ErrorCases), MemberType = typeof(ResultMappingTests))]
    public async Task Error_responses_include_the_mapped_status_and_type(ErrorKind kind, int status, string type)
    {
        var result = Result.Error("Operation failed.", kind);

        var body = await ExecuteBothAsync(result.ToResult(), result.ToActionResult, status);

        body.GetProperty("title").GetString().ShouldBe($"{kind}. There has been a problem with your request.");
        body.GetProperty("detail").GetString().ShouldBe("Operation failed.");
        body.GetProperty("type").GetString().ShouldBe(type);
    }

    [Fact]
    public async Task Custom_problem_types_survive_serialization()
    {
        const string type = "https://example.com/problems/user-missing";
        var result = Result<string>.NotFound();

        var body = await ExecuteBothAsync(result.ToResult(options => options.WithType(type)),
            controller => result.ToActionResult(controller, options => options.WithType(type)), 404);

        body.GetProperty("type").GetString().ShouldBe(type);
    }

    [Fact]
    public async Task Invalid_preserves_all_messages_per_field_in_order()
    {
        var result = Result<int>.Invalid(new Dictionary<string, string[]>
        {
            ["Email"] = ["Required.", "Invalid format."],
            ["Name"] = ["Too long."]
        });

        var body = await ExecuteBothAsync(result.ToResult(), result.ToActionResult, 400);

        var errors = body.GetProperty("errors");
        errors.GetProperty("Email").Deserialize<string[]>().ShouldBe(new[] { "Required.", "Invalid format." });
        errors.GetProperty("Name").Deserialize<string[]>().ShouldBe(new[] { "Too long." });
    }

    [Fact]
    public async Task NotFound_identifies_the_404_problem_type()
    {
        var result = Result.NotFound();

        var body = await ExecuteBothAsync(result.ToResult(), result.ToActionResult, 404);

        body.GetProperty("type").GetString().ShouldBe("https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.5");
    }

    private static async Task<JsonElement> ExecuteBothAsync(
        IResult minimal, Func<ControllerBase, IActionResult> mapController, int expectedStatus)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers();
        await using var provider = services.BuildServiceProvider();

        var minimalBody = await ExecuteAsync(minimal.ExecuteAsync);
        var controllerBody = await ExecuteAsync(context =>
        {
            var controller = new DummyController { ControllerContext = new ControllerContext { HttpContext = context } };
            return mapController(controller).ExecuteResultAsync(controller.ControllerContext);
        });

        JsonElement.DeepEquals(minimalBody, controllerBody).ShouldBeTrue(
            $"Minimal API returned {minimalBody} and MVC returned {controllerBody}");
        if (expectedStatus >= 400)
        {
            minimalBody.GetProperty("status").GetInt32().ShouldBe(expectedStatus);
            minimalBody.GetProperty("traceId").GetString().ShouldBe("request-123");
            minimalBody.GetProperty("instance").GetString().ShouldBe("/users/42");
        }

        return minimalBody;

        async Task<JsonElement> ExecuteAsync(Func<HttpContext, Task> execute)
        {
            using var body = new MemoryStream();
            var context = new DefaultHttpContext
            {
                RequestServices = provider,
                TraceIdentifier = "request-123",
                Request = { Path = "/users/42" },
                Response = { Body = body }
            };

            await execute(context);

            context.Response.StatusCode.ShouldBe(expectedStatus);
            var mediaType = context.Response.GetTypedHeaders().ContentType?.MediaType.Value;
            mediaType.ShouldBe(expectedStatus >= 400 ? "application/problem+json" : "application/json");
            return JsonSerializer.Deserialize<JsonElement>(body.ToArray());
        }
    }
}
