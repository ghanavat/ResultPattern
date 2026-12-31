using FluentValidation.Results;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Mapping;
using Ghanavats.ResultPattern.ProblemDetailsHandlers;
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
    public async Task Success_Preserves_The_Original_Envelope(bool useAsync)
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
    public async Task Typed_Success_Preserves_The_Payload_And_Message(bool useAsync)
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
    public async Task ErrorKind_Determines_Status_And_Problem_Type(ErrorKind kind, int status, string type)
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
    public async Task NotFound_Returns_A_404_Problem(bool useAsync)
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
    public async Task Invalid_Returns_Field_Errors_As_A_Validation_Problem(bool useAsync)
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

    [Fact]
    public void ToResult_Returns_Created_Response_With_201_And_Data_Omitted()
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/41");
        var result = Result<int>.Success(41, "New age record created.");

        // Act
        var actual = result.ToResult(HttpSuccess.Created(expectedUri));

        // Assert
        var actualResult = Assert.IsType<Created>(actual);
        Assert.Equal(StatusCodes.Status201Created, actualResult.StatusCode);
        Assert.Equal(expectedUri.ToString(), actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_Created_Response_WithEscapedAbsoluteUri_WhenOriginalLocationHasLiteralSpace()
    {
        // Arrange
        var actualUriWithLiteralSpace = new Uri("https://example.com/users/ 41");
        var expectedUriWithEncodedSpace = new Uri("https://example.com/users/%2041");
        var result = Result<int>.Success(41, "New age record created.");

        // Act
        var actual = result.ToResult(HttpSuccess.Created(actualUriWithLiteralSpace));

        // Assert
        var actualResult = Assert.IsType<Created>(actual);
        Assert.Equal(StatusCodes.Status201Created, actualResult.StatusCode);
        Assert.Equal(expectedUriWithEncodedSpace.OriginalString, actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_Created_Response_WithEscapedRelativeUri_WhenOriginalLocationHasLiteralSpace()
    {
        // Arrange
        var actualUriWithLiteralSpace = new Uri("/users/ 41", UriKind.Relative);
        const string expectedUriWithEncodedSpace = "/users/%2041";
        var result = Result<int>.Success(41, "New age record created.");

        // Act
        var actual = result.ToResult(HttpSuccess.Created(actualUriWithLiteralSpace));

        // Assert
        var actualResult = Assert.IsType<Created>(actual);
        Assert.Equal(StatusCodes.Status201Created, actualResult.StatusCode);
        Assert.Equal(expectedUriWithEncodedSpace, actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_Accepted_Response_WithEscapedAbsoluteUri_WhenOriginalLocationHasLiteralSpace()
    {
        // Arrange
        var actualUriWithLiteralSpace = new Uri("https://example.com/users/ 41");
        var expectedUriWithEncodedSpace = new Uri("https://example.com/users/%2041");
        var result = Result<int>.Success(111, "Request received.");

        // Act
        var actual = result.ToResult(HttpSuccess.Accepted(actualUriWithLiteralSpace));

        // Assert
        var actualResult = Assert.IsType<Accepted>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Equal(expectedUriWithEncodedSpace.OriginalString, actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_Accepted_Response_WithEscapedRelativeUri_WhenOriginalLocationHasLiteralSpace()
    {
        // Arrange
        var actualUriWithLiteralSpace = new Uri("/users/ 41", UriKind.Relative);
        const string expectedUriWithEncodedSpace = "/users/%2041";
        var result = Result<int>.Success(41, "New age record created.");

        // Act
        var actual = result.ToResult(HttpSuccess.Accepted(actualUriWithLiteralSpace));

        // Assert
        var actualResult = Assert.IsType<Accepted>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Equal(expectedUriWithEncodedSpace, actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_Accepted_Response_With_202_And_Data_Omitted()
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/41");
        var result = Result<int>.Success(41, "Request received.");

        // Act
        var actual = result.ToResult(HttpSuccess.Accepted(expectedUri));

        // Assert
        var actualResult = Assert.IsType<Accepted>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Equal(expectedUri.ToString(), actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_Accepted_Response_With_202_And_Data_Omitted_WhenLocationNotProvided()
    {
        // Arrange
        var result = Result<int>.Success(41, "Request received.");

        // Act
        var actual = result.ToResult(HttpSuccess.Accepted());

        // Assert
        var actualResult = Assert.IsType<Accepted>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Null(actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_NoContent_Response_With_204_And_Data_Omitted()
    {
        // Arrange
        var result = Result<int>.Success(1, "User deleted.");

        // Act
        var actual = result.ToResult(HttpSuccess.NoContent());

        // Assert
        var actualResult = Assert.IsType<NoContent>(actual);
        Assert.Equal(StatusCodes.Status204NoContent, actualResult.StatusCode);
    }

    [Fact]
    public void ToResult_WithNullOptions_PreservesDefaultSuccessEnvelope()
    {
        // Arrange
        var result = Result<int>.Success(41, "Request received.");

        // Act
        var actual = result.ToResult(null);

        // Assert
        var actualResult = Assert.IsType<Ok<Result<int>>>(actual);
        Assert.Equal(StatusCodes.Status200OK, actualResult.StatusCode);
        Assert.NotNull(actualResult.Value);
        Assert.Equal(41, actualResult.Value.Data);
        Assert.Equal("Request received.", actualResult.Value.SuccessMessage);
    }

    [Fact]
    public void ToResult_ShouldReturnProblemDetails_WhenResultIsFailure_SuppliedWithCreated()
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/41");
        var result = Result<int>.Error("Something is wrong.");

        // Act
        var actual = result.ToResult(HttpSuccess.Created(expectedUri));

        // Assert
        var actualResult = Assert.IsType<ProblemDetailsResult<ProblemDetails>>(actual);

        Assert.Equal(ResultStatus.Error, result.Status);
        Assert.Equal(StatusCodes.Status500InternalServerError, actualResult.StatusCode);
        Assert.Equal("Something is wrong.", actualResult.Value.Detail);
    }

    [Theory]
    [InlineData(41)]
    [InlineData(0)]
    public void ToResult_Returns_Created201_Response_With_Data_WhenDataProvided(int expectedSuccessData)
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/create/123");
        var result = Result<int>.Success(expectedSuccessData, "User created.");

        // Act
        var actual = result.ToResult(HttpSuccess.CreatedWithData(expectedUri));

        // Assert
        var actualResult = Assert.IsType<Created<Result<int>>>(actual);
        Assert.Equal(StatusCodes.Status201Created, actualResult.StatusCode);
        Assert.Equal(expectedUri.OriginalString, actualResult.Location);
        Assert.NotNull(actualResult.Value);
        Assert.Equal("User created.", actualResult.Value.SuccessMessage);
        Assert.Equal(expectedSuccessData, actualResult.Value.Data);
    }

    [Fact]
    public void ToResult_Returns_Created201WithNoBody_Response_Without_Data_WhenDataProvidedNull()
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/create/123");
        var result = Result<int?>.Success(null, "User created.");

        // Act
        var actual = result.ToResult(HttpSuccess.CreatedWithData(expectedUri));

        // Assert
        var actualResult = Assert.IsType<Created>(actual);
        Assert.Equal(StatusCodes.Status201Created, actualResult.StatusCode);
        Assert.Equal(expectedUri.OriginalString, actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_Created201_Response_WhenDataNotProvided()
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/create/123");
        Result<int> result = Result.Success();

        // Act
        var actual = result.ToResult(HttpSuccess.CreatedWithData(expectedUri));

        // Assert
        var actualResult = Assert.IsType<Created>(actual);
        Assert.Equal(StatusCodes.Status201Created, actualResult.StatusCode);
        Assert.Equal(expectedUri.OriginalString, actualResult.Location);
    }
    
    [Theory]
    [InlineData(41)]
    [InlineData(0)]
    public void ToResult_Returns_Accepted202_Response_With_Data_WhenDataProvided(int expectedSuccessData)
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/process/");
        var result = Result<int>.Success(expectedSuccessData, "Request received.");

        // Act
        var actual = result.ToResult(HttpSuccess.AcceptedWithData(expectedUri));

        // Assert
        var actualResult = Assert.IsType<Accepted<Result<int>>>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Equal(expectedUri.OriginalString, actualResult.Location);
        Assert.NotNull(actualResult.Value);
        Assert.Equal("Request received.", actualResult.Value.SuccessMessage);
        Assert.Equal(expectedSuccessData, actualResult.Value.Data);
    }

    [Fact]
    public void ToResult_Returns_Accepted202WithNoBody_Response_Without_Data_WhenDataProvidedNull()
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/process/");
        var result = Result<int?>.Success(null, "Request received.");

        // Act
        var actual = result.ToResult(HttpSuccess.AcceptedWithData(expectedUri));

        // Assert
        var actualResult = Assert.IsType<Accepted>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Equal(expectedUri.OriginalString, actualResult.Location);
    }

    [Fact]
    public void ToResult_Returns_Accepted202_Response_WhenDataNotProvided()
    {
        // Arrange
        var expectedUri = new Uri("https://example.com/users/process/");
        Result<int> result = Result.Success();

        // Act
        var actual = result.ToResult(HttpSuccess.AcceptedWithData(expectedUri));

        // Assert
        var actualResult = Assert.IsType<Accepted>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Equal(expectedUri.OriginalString, actualResult.Location);
    }
    
    [Fact]
    public void ToResult_Returns_Accepted202_Response_WhenDataProvidedWithNoLocation()
    {
        // Arrange
        var result = Result<bool>.Success(true, "Accepted.");

        // Act
        var actual = result.ToResult(HttpSuccess.AcceptedWithData());

        // Assert
        var actualResult = Assert.IsType<Accepted<Result<bool>>>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Null(actualResult.Location);
        Assert.NotNull(actualResult.Value);
        Assert.True(actualResult.Value.Data);
        Assert.Equal("Accepted.", actualResult.Value.SuccessMessage);
    }

    [Fact]
    public void ToResult_Accepted202_ShouldProduceResponseWithNoBody_WhenHttpSuccessHasAcceptedWithDataAndNoDataProvided()
    {
        // Arrange
        Result<int> result = Result.Success();

        // Act
        var actual = result.ToResult(HttpSuccess.AcceptedWithData());

        // Assert
        var actualResult = Assert.IsType<Accepted>(actual);
        Assert.Equal(StatusCodes.Status202Accepted, actualResult.StatusCode);
        Assert.Null(actualResult.Location);
    }

    [Fact]
    public async Task ToResultAsync_CreatedWithData_CompletesSynchronouslyAndPreservesEnvelope()
    {
        // Arrange
        var location = new Uri("https://example.com/users/41");
        var result = Result<int>.Success(41, "User created.");

        // Act
        var mapping = result.ToResultAsync(HttpSuccess.CreatedWithData(location));

        // Assert
        Assert.True(mapping.IsCompletedSuccessfully);
        var created = Assert.IsType<Created<Result<int>>>(await mapping);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(location.OriginalString, created.Location);
        Assert.Same(result, created.Value);
    }

    [Fact]
    public async Task ToResultAsync_NotFound_Returns404WithCustomProblemType()
    {
        // Arrange
        const string customType = "https://example.com/problems/user-missing";
        var result = Result.NotFound();

        // Act
        var actual = await result.ToResultAsync(HttpSuccess.NoContent(), options => options.WithType(customType));

        // Assert
        var response = Assert.IsType<IStatusCodeHttpResult>(actual, exactMatch: false);
        Assert.Equal(StatusCodes.Status404NotFound, response.StatusCode);
        var problem = Assert.IsType<IValueHttpResult<ProblemDetails>>(actual, exactMatch: false).Value;
        Assert.NotNull(problem);
        Assert.Equal(response.StatusCode, problem.Status);
        Assert.Equal(customType, problem.Type);
    }

    [Fact]
    public async Task ToResultAsync_WithPositionalNull_PreservesDefaultSuccessEnvelopes()
    {
        // Arrange
        var result = Result.Success();
        var typed = Result<int>.Success(41, "Request received.");

        // Act
        var response = await result.ToResultAsync(null);
        var typedResponse = await typed.ToResultAsync(null);

        // Assert
        Assert.Same(result, Assert.IsType<Ok<Result<Result>>>(response).Value);
        Assert.Same(typed, Assert.IsType<Ok<Result<int>>>(typedResponse).Value);
    }

    [Fact]
    public void ToResultAsync_WithNullSuccess_ThrowsArgumentNullExceptionSynchronously()
    {
        // Arrange
        var result = Result<int>.Success(41);

        // Act/Assert
        Assert.Throws<ArgumentNullException>("success", () =>
        {
            _ = result.ToResultAsync(success: null!);
        });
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
