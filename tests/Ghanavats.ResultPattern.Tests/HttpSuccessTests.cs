using System.Net;
using Ghanavats.ResultPattern.Mapping;

namespace Ghanavats.ResultPattern.Tests;

public class HttpSuccessTests
{
    [Fact]
    public void HttpSuccess_Accepted_ShouldCorrectlyPopulateStatusCodeAndLeaveLocationAsNull_WhenOptionalLocationNotProvided()
    {
        // Arrange/Act
        var acceptedSuccess = HttpSuccess.Accepted();

        // Assert
        Assert.Equal(HttpStatusCode.Accepted, acceptedSuccess.StatusCode);
        Assert.Null(acceptedSuccess.Location);
    }

    [Theory]
    [InlineData("/users/41", UriKind.Relative)]
    [InlineData("https://example.com/users/41", UriKind.Absolute)]
    public void HttpSuccess_Accepted_ShouldCorrectlyPopulateStatusCodeAndLocation(string expectedLocation, UriKind expectedUriKind)
    {
        // Arrange/Act
        var expectedUri = new Uri(expectedLocation, expectedUriKind);
        var acceptedSuccess = HttpSuccess.Accepted(expectedUri);

        // Assert
        Assert.Equal(HttpStatusCode.Accepted, acceptedSuccess.StatusCode);
        Assert.Equal(expectedUri, acceptedSuccess.Location);
    }

    [Theory]
    [InlineData("/users/41", UriKind.Relative)]
    [InlineData("https://example.com/users/41", UriKind.Absolute)]
    public void HttpSuccess_Created_ShouldCorrectlyPopulateStatusCodeAndLocation(string expectedLocation, UriKind expectedUriKind)
    {
        // Arrange/Act
        var expectedUri = new Uri(expectedLocation, expectedUriKind);
        var createdSuccess = HttpSuccess.Created(expectedUri);

        // Assert
        Assert.Equal(HttpStatusCode.Created, createdSuccess.StatusCode);
        Assert.Equal(expectedUri, createdSuccess.Location);
    }

    [Fact]
    public void HttpSuccess_CreatedShouldThrowArgumentNullException_WhenLocationIsNull()
    {
        // Arrange/Act/Assert
        var actualException = Assert.Throws<ArgumentNullException>(() => HttpSuccess.Created(null!));
        Assert.Equal("location", actualException.ParamName);
    }

    [Fact]
    public void HttpSuccess_NoContent_ShouldCorrectlyPopulateStatusCodeAndLeaveAsNull()
    {
        // Arrange/Act
        var noContentSuccess = HttpSuccess.NoContent();

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, noContentSuccess.StatusCode);
        Assert.Null(noContentSuccess.Location);
    }

    [Fact]
    public void HttpSuccess_CreateWithData_ShouldCorrectlyPropagateDataFromOriginalResult()
    {
        // Arrange
        var expectedLocation = new Uri("https://example.com/users/create");

        // Act
        var actual = HttpSuccess.CreatedWithData(expectedLocation);

        // Assert
        Assert.Equal(HttpStatusCode.Created, actual.StatusCode);
        Assert.Equal(expectedLocation, actual.Location);
        Assert.True(actual.WithData);
    }
    
    [Fact]
    public void ToResult_Created201_ThrowsException_WhenHttpSuccessHasCreatedWithDataNull()
    {
        // Arrange/Act/Assert
        var actualException = Assert.Throws<ArgumentNullException>(() => HttpSuccess.CreatedWithData(null!));
        Assert.Equal("location", actualException.ParamName);
    }
}
