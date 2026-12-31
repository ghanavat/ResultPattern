using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Mapping;
using Ghanavats.ResultPattern.Tests.DummyData;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ghanavats.ResultPattern.Tests.MappingTests;

public class ActionResultMappingTests
{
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
    
    [Fact]
    public void ToActionResult_Should_ReturnCreatedResultWithoutResponseBody()
    {
        // Arrange
        var result = Result<int>.Success(41, "User created.");
        var location = new Uri("https://example.com/users/41");
        
        // Act
        var actual = result.ToActionResult(_controller, HttpSuccess.Created(location));
        
        // Assert
        var actualResult = Assert.IsType<CreatedResult>(actual);
        Assert.Equal(StatusCodes.Status201Created, actualResult.StatusCode);
        Assert.Null(actualResult.Value);
        Assert.Equal(location.OriginalString, actualResult.Location);
    }

    [Theory]
    [InlineData(41)]
    [InlineData(0)]
    public void ToActionResult_CreatedWithData_PreservesOriginalEnvelope(int id)
    {
        // Arrange
        var result = Result<int>.Success(id, "User created.");
        var location = new Uri($"https://example.com/users/{id}");

        // Act
        var actual = result.ToActionResult(_controller, HttpSuccess.CreatedWithData(location));

        // Assert
        var created = Assert.IsType<CreatedResult>(actual);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(location.OriginalString, created.Location);
        Assert.Same(result, created.Value);
    }

    [Theory]
    [InlineData("/users/John Doe?ref=a%2Fb", UriKind.Relative, "/users/John%20Doe?ref=a%2Fb")]
    [InlineData("https://example.com/users/John Doe", UriKind.Absolute, "https://example.com/users/John%20Doe")]
    public void ToActionResult_CreatedAndAccepted_EscapeLocationOnce(string uri, UriKind kind, string expected)
    {
        // Arrange
        var result = Result.Success();
        var location = new Uri(uri, kind);

        // Act
        var created = result.ToActionResult(_controller, HttpSuccess.Created(location));
        var accepted = result.ToActionResult(_controller, HttpSuccess.Accepted(location));

        // Assert
        Assert.Equal(expected, Assert.IsType<CreatedResult>(created).Location);
        Assert.Equal(expected, Assert.IsType<AcceptedResult>(accepted).Location);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://example.com/jobs/41")]
    public void ToActionResult_Accepted_OmitsAvailableData(string? location)
    {
        // Arrange
        var result = Result<int>.Success(41, "Request received.");
        var success = location is null ? HttpSuccess.Accepted() : HttpSuccess.Accepted(new Uri(location));

        // Act
        var actual = result.ToActionResult(_controller, success);

        // Assert
        var accepted = Assert.IsType<AcceptedResult>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, accepted.StatusCode);
        Assert.Equal(location, accepted.Location);
        Assert.Null(accepted.Value);
    }

    [Fact]
    public void ToActionResult_AcceptedWithData_PreservesLocationAndOriginalEnvelope()
    {
        // Arrange
        var result = Result<int>.Success(41, "Request received.");
        var location = new Uri("/jobs/41", UriKind.Relative);

        // Act
        var actual = result.ToActionResult(_controller, HttpSuccess.AcceptedWithData(location));

        // Assert
        var accepted = Assert.IsType<AcceptedResult>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, accepted.StatusCode);
        Assert.Equal(location.OriginalString, accepted.Location);
        Assert.Same(result, accepted.Value);
    }

    [Fact]
    public void ToActionResult_AcceptedWithData_PreservesFalseWithoutLocation()
    {
        // Arrange
        var result = Result<bool>.Success(false, "Request queued.");

        // Act
        var actual = result.ToActionResult(_controller, HttpSuccess.AcceptedWithData());

        // Assert
        var accepted = Assert.IsType<AcceptedResult>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, accepted.StatusCode);
        Assert.Null(accepted.Location);
        Assert.Same(result, accepted.Value);
    }

    [Fact]
    public void ToActionResult_WithData_OmitsBodyWhenNoValueWasSupplied()
    {
        // Arrange
        Result<int> result = Result.Success();
        var location = new Uri("/users/41", UriKind.Relative);

        // Act
        var created = result.ToActionResult(_controller, HttpSuccess.CreatedWithData(location));
        var accepted = result.ToActionResult(_controller, HttpSuccess.AcceptedWithData());

        // Assert
        var createdResult = Assert.IsType<CreatedResult>(created);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);
        Assert.Equal(location.OriginalString, createdResult.Location);
        Assert.Null(createdResult.Value);

        var acceptedResult = Assert.IsType<AcceptedResult>(accepted);
        Assert.Equal(StatusCodes.Status202Accepted, acceptedResult.StatusCode);
        Assert.Null(acceptedResult.Location);
        Assert.Null(acceptedResult.Value);
    }

    [Fact]
    public void ToActionResult_WithData_OmitsBodyWhenOnlyAMessageIsPresent()
    {
        // Arrange
        var result = Result<string?>.Success(null, "Request received.");
        var location = new Uri("/users/41", UriKind.Relative);

        // Act
        var created = result.ToActionResult(_controller, HttpSuccess.CreatedWithData(location));
        var accepted = result.ToActionResult(_controller, HttpSuccess.AcceptedWithData(location));

        // Assert
        Assert.Null(Assert.IsType<CreatedResult>(created).Value);
        var acceptedResult = Assert.IsType<AcceptedResult>(accepted);
        Assert.Equal(location.OriginalString, acceptedResult.Location);
        Assert.Null(acceptedResult.Value);
    }

    [Fact]
    public void ToActionResult_NoContent_OmitsAvailableDataAndSkipsProblemOptions()
    {
        // Arrange
        var result = Result<int>.Success(41, "User deleted.");

        // Act
        var actual = result.ToActionResult(_controller, HttpSuccess.NoContent(),
            _ => Assert.Fail("A success must skip the problem details callback."));

        // Assert
        var noContent = Assert.IsType<NoContentResult>(actual);
        Assert.Equal(StatusCodes.Status204NoContent, noContent.StatusCode);
    }

    [Fact]
    public void ToActionResult_Conflict_Returns409WithOriginalDetail()
    {
        // Arrange
        var result = Result<int>.Error("User already exists.", ErrorKind.Conflict);
        var location = new Uri("/users/41", UriKind.Relative);

        // Act
        var actual = result.ToActionResult(_controller, HttpSuccess.CreatedWithData(location));

        // Assert
        var response = Assert.IsType<ObjectResult>(actual);
        Assert.Equal(StatusCodes.Status409Conflict, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(response.Value);
        Assert.Equal(response.StatusCode, problem.Status);
        Assert.Equal("User already exists.", problem.Detail);
    }

    [Fact]
    public void ToActionResult_Invalid_Returns400WithValidationErrors()
    {
        // Arrange
        var result = Result.Invalid(new Dictionary<string, string[]> { ["Name"] = ["Required."] });

        // Act
        var actual = result.ToActionResult(_controller, HttpSuccess.Accepted());

        // Assert
        var response = Assert.IsType<BadRequestObjectResult>(actual);
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        var problem = Assert.IsType<ValidationProblemDetails>(response.Value);
        Assert.Equal("Required.", Assert.Single(problem.Errors["Name"]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ToActionResult_NotFound_PreservesCustomProblemTypeAndRequestDetails(bool useAsync)
    {
        // Arrange
        const string customType = "https://example.com/problems/user-missing";
        var result = Result.NotFound();
        var success = HttpSuccess.NoContent();

        // Act
        var actual = useAsync
            ? await result.ToActionResultAsync(_controller, success, options => options.WithType(customType))
            : result.ToActionResult(_controller, success, options => options.WithType(customType));

        // Assert
        var response = Assert.IsType<NotFoundObjectResult>(actual);
        Assert.Equal(StatusCodes.Status404NotFound, response.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(response.Value);
        Assert.Equal(customType, problem.Type);
        Assert.Equal("/users", problem.Instance);
        Assert.Equal("request-1", problem.Extensions["traceId"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ToActionResult_WithPositionalNull_PreservesDefaultSuccessEnvelopes(bool useAsync)
    {
        // Arrange
        var result = Result.Success();
        var typed = Result<int>.Success(41, "User found.");

        // Act
        var response = useAsync
            ? await result.ToActionResultAsync(_controller, null)
            : result.ToActionResult(_controller, null);
        var typedResponse = useAsync
            ? await typed.ToActionResultAsync(_controller, null)
            : typed.ToActionResult(_controller, null);

        // Assert
        Assert.Same(result, Assert.IsType<OkObjectResult>(response).Value);
        Assert.Same(typed, Assert.IsType<OkObjectResult>(typedResponse).Value);
    }

    [Fact]
    public void ToActionResult_WithNullResult_ThrowsArgumentNullException()
    {
        Result<int> result = null!;

        Assert.Throws<ArgumentNullException>("result", () => result.ToActionResult(_controller, HttpSuccess.NoContent()));
    }

    [Fact]
    public void ToActionResult_WithNullController_ThrowsArgumentNullException()
    {
        var result = Result.Success();

        Assert.Throws<ArgumentNullException>("controller", () => result.ToActionResult(null!, HttpSuccess.NoContent()));
    }

    [Fact]
    public void ToActionResult_WithNullSuccess_ThrowsArgumentNullException()
    {
        var result = Result.Success();

        Assert.Throws<ArgumentNullException>("success", () => result.ToActionResult(_controller, success: null!));
    }

    [Fact]
    public async Task ToActionResultAsync_CreatedWithData_CompletesSynchronouslyAndPreservesEnvelope()
    {
        // Arrange
        var result = Result<int>.Success(41, "User created.");
        var location = new Uri("/users/41", UriKind.Relative);

        // Act
        var mapping = result.ToActionResultAsync(_controller, HttpSuccess.CreatedWithData(location));

        // Assert
        Assert.True(mapping.IsCompletedSuccessfully);
        var created = Assert.IsType<CreatedResult>(await mapping);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(location.OriginalString, created.Location);
        Assert.Same(result, created.Value);
    }

    [Fact]
    public void ToActionResultAsync_WithNullSuccess_ThrowsArgumentNullExceptionSynchronously()
    {
        // Arrange
        var result = Result<int>.Success(41);

        // Act/Assert
        Assert.Throws<ArgumentNullException>("success", () =>
        {
            _ = result.ToActionResultAsync(_controller, success: null!);
        });
    }
}
