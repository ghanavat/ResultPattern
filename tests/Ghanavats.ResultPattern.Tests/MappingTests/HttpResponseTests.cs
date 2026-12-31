using System.Net.Http.Headers;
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

        var responses = await ExecuteBothAsync(result.ToResult(), result.ToActionResult);
        var body = responses.AssertJson(200);

        body.EnumerateObject().Count().ShouldBe(2);
        body.GetProperty("data").GetInt32().ShouldBe(42);
        body.GetProperty("successMessage").GetString().ShouldBe("Saved");
    }

    [Fact]
    public async Task Success_without_a_payload_keeps_the_same_envelope()
    {
        var result = Result.Success();

        var responses = await ExecuteBothAsync(result.ToResult(), result.ToActionResult);
        var body = responses.AssertJson(200);

        body.EnumerateObject().Count().ShouldBe(2);
        body.GetProperty("data").ValueKind.ShouldBe(JsonValueKind.Null);
        body.GetProperty("successMessage").GetString().ShouldBe(string.Empty);
    }

    [Fact]
    public async Task Created_omits_available_data_and_escapes_the_location_once()
    {
        var result = Result<int>.Success(42, "User created.");
        var location = new Uri("/users/John Doe?ref=a%2Fb", UriKind.Relative);

        var responses = await ExecuteBothAsync(result, HttpSuccess.Created(location));

        responses.AssertBodyless(201, "/users/John%20Doe?ref=a%2Fb");
    }

    [Theory]
    [InlineData(42)]
    [InlineData(0)]
    public async Task Created_with_data_returns_the_success_envelope_and_location(int id)
    {
        var result = Result<int>.Success(id, "User created.");
        var location = new Uri($"https://example.com/users/{id}");

        var responses = await ExecuteBothAsync(result, HttpSuccess.CreatedWithData(location));

        var body = responses.AssertJson(201, location.OriginalString);
        body.EnumerateObject().Count().ShouldBe(2);
        body.GetProperty("data").GetInt32().ShouldBe(id);
        body.GetProperty("successMessage").GetString().ShouldBe("User created.");
    }

    [Fact]
    public async Task Created_with_data_keeps_201_and_location_when_no_value_was_supplied()
    {
        Result<int> result = Result.Success();
        var location = new Uri("/users/42", UriKind.Relative);

        var responses = await ExecuteBothAsync(result, HttpSuccess.CreatedWithData(location));

        responses.AssertBodyless(201, "/users/42");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("https://example.com/jobs/job 42", "https://example.com/jobs/job%2042")]
    public async Task Accepted_omits_available_data_with_or_without_a_location(string? uri, string? expectedLocation)
    {
        var result = Result<int>.Success(42, "Request received.");
        var success = uri is null ? HttpSuccess.Accepted() : HttpSuccess.Accepted(new Uri(uri));

        var responses = await ExecuteBothAsync(result, success);

        responses.AssertBodyless(202, expectedLocation);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("/jobs/job 42", "/jobs/job%2042")]
    public async Task Accepted_with_data_preserves_false_with_or_without_a_location(string? uri, string? expectedLocation)
    {
        var result = Result<bool>.Success(false, "Request queued.");
        var success = uri is null
            ? HttpSuccess.AcceptedWithData()
            : HttpSuccess.AcceptedWithData(new Uri(uri, UriKind.Relative));

        var responses = await ExecuteBothAsync(result, success);

        var body = responses.AssertJson(202, expectedLocation);
        body.EnumerateObject().Count().ShouldBe(2);
        body.GetProperty("data").GetBoolean().ShouldBeFalse();
        body.GetProperty("successMessage").GetString().ShouldBe("Request queued.");
    }

    [Fact]
    public async Task Accepted_with_data_keeps_202_and_location_when_only_a_message_is_present()
    {
        var result = Result<string?>.Success(null, "Request queued.");
        var location = new Uri("/jobs/42", UriKind.Relative);

        var responses = await ExecuteBothAsync(result, HttpSuccess.AcceptedWithData(location));

        responses.AssertBodyless(202, "/jobs/42");
    }

    [Fact]
    public async Task Accepted_with_data_omits_both_body_and_location_when_neither_is_supplied()
    {
        var responses = await ExecuteBothAsync(Result.Success(), HttpSuccess.AcceptedWithData());

        responses.AssertBodyless(202);
    }

    [Fact]
    public async Task No_content_omits_available_data_and_location()
    {
        var result = Result<int>.Success(42, "User deleted.");

        var responses = await ExecuteBothAsync(result, HttpSuccess.NoContent());

        responses.AssertBodyless(204);
    }

    [Fact]
    public async Task NotFound_returns_problem_details_without_the_configured_creation_location()
    {
        var result = Result<int>.NotFound();
        var success = HttpSuccess.CreatedWithData(new Uri("/users/42", UriKind.Relative));

        var responses = await ExecuteBothAsync(result, success);

        var body = responses.AssertJson(404);
        body.GetProperty("type").GetString().ShouldBe("https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.5");
    }

    [Theory]
    [MemberData(nameof(ResultMappingTests.ErrorCases), MemberType = typeof(ResultMappingTests))]
    public async Task Error_responses_include_the_mapped_status_and_type(ErrorKind kind, int status, string type)
    {
        var result = Result.Error("Operation failed.", kind);

        var responses = await ExecuteBothAsync(result.ToResult(), result.ToActionResult);
        var body = responses.AssertJson(status);

        body.GetProperty("title").GetString().ShouldBe($"{kind}. There has been a problem with your request.");
        body.GetProperty("detail").GetString().ShouldBe("Operation failed.");
        body.GetProperty("type").GetString().ShouldBe(type);
    }

    [Fact]
    public async Task Custom_problem_types_survive_serialization()
    {
        const string type = "https://example.com/problems/user-missing";
        var result = Result<string>.NotFound();

        var responses = await ExecuteBothAsync(result.ToResult(options => options.WithType(type)),
            controller => result.ToActionResult(controller, options => options.WithType(type)));
        var body = responses.AssertJson(404);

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

        var responses = await ExecuteBothAsync(result.ToResult(), result.ToActionResult);
        var body = responses.AssertJson(400);

        var errors = body.GetProperty("errors");
        errors.GetProperty("Email").Deserialize<string[]>().ShouldBe(["Required.", "Invalid format."]);
        errors.GetProperty("Name").Deserialize<string[]>().ShouldBe(["Too long."]);
    }

    [Fact]
    public async Task NotFound_identifies_the_404_problem_type()
    {
        var result = Result.NotFound();

        var responses = await ExecuteBothAsync(result.ToResult(), result.ToActionResult);
        var body = responses.AssertJson(404);

        body.GetProperty("type").GetString().ShouldBe("https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.5");
    }

    private static Task<ResponsePair> ExecuteBothAsync<T>(Result<T> result, HttpSuccess success)
        => ExecuteBothAsync(result.ToResult(success), controller => result.ToActionResult(controller, success));

    private static async Task<ResponsePair> ExecuteBothAsync(
        IResult minimal, Func<ControllerBase, IActionResult> mapController)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers();
        await using var provider = services.BuildServiceProvider();

        var minimalResponse = await ExecuteAsync(minimal.ExecuteAsync);
        var controllerResponse = await ExecuteAsync(context =>
        {
            var controller = new DummyController { ControllerContext = new ControllerContext { HttpContext = context } };
            return mapController(controller).ExecuteResultAsync(controller.ControllerContext);
        });

        return new ResponsePair(minimalResponse, controllerResponse);

        async Task<CapturedResponse> ExecuteAsync(Func<HttpContext, Task> execute)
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

            var response = context.Response;
            var location = response.Headers.TryGetValue("Location", out var value) ? value.ToString() : null;
            return new CapturedResponse(response.StatusCode, response.ContentType, location, body.ToArray());
        }
    }

    private sealed record CapturedResponse(int StatusCode, string? ContentType, string? Location, byte[] Body);

    private sealed record ResponsePair(CapturedResponse Minimal, CapturedResponse Mvc)
    {
        public void AssertBodyless(int expectedStatus, string? expectedLocation = null)
        {
            AssertStatusAndLocation(expectedStatus, expectedLocation);
            Assert.Empty(Minimal.Body);
            Assert.Empty(Mvc.Body);
            Assert.Null(Minimal.ContentType);
            Assert.Null(Mvc.ContentType);
        }

        public JsonElement AssertJson(int expectedStatus, string? expectedLocation = null)
        {
            AssertStatusAndLocation(expectedStatus, expectedLocation);
            var expectedMediaType = expectedStatus >= 400 ? "application/problem+json" : "application/json";
            var minimalBody = ReadJson(Minimal, expectedMediaType);
            var controllerBody = ReadJson(Mvc, expectedMediaType);

            JsonElement.DeepEquals(minimalBody, controllerBody).ShouldBeTrue(
                $"Minimal API returned {minimalBody} and MVC returned {controllerBody}");
            if (expectedStatus >= 400)
            {
                minimalBody.GetProperty("status").GetInt32().ShouldBe(expectedStatus);
                minimalBody.GetProperty("traceId").GetString().ShouldBe("request-123");
                minimalBody.GetProperty("instance").GetString().ShouldBe("/users/42");
            }

            return minimalBody;
        }

        private void AssertStatusAndLocation(int expectedStatus, string? expectedLocation)
        {
            Assert.Equal(expectedStatus, Minimal.StatusCode);
            Assert.Equal(expectedStatus, Mvc.StatusCode);
            Assert.Equal(expectedLocation, Minimal.Location);
            Assert.Equal(expectedLocation, Mvc.Location);
        }

        private static JsonElement ReadJson(CapturedResponse response, string expectedMediaType)
        {
            Assert.NotNull(response.ContentType);
            Assert.Equal(expectedMediaType, MediaTypeHeaderValue.Parse(response.ContentType).MediaType);
            Assert.NotEmpty(response.Body);
            return JsonSerializer.Deserialize<JsonElement>(response.Body);
        }
    }
}
