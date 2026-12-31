using System.Net;

namespace Ghanavats.ResultPattern.Mapping;

/// <summary>
/// Represents an HTTP success result with a success status code and an optional resource location.
/// </summary>
/// <remarks>
/// Use this type to describe successful HTTP outcomes such as created, accepted, or no-content responses.
/// Instances are created through the provided factory methods to ensure the result uses an appropriate success status code.
/// </remarks>
public sealed class HttpSuccess
{
    /// <summary>
    /// Gets the HTTP status code that represents the successful result.
    /// </summary>
    /// <value>
    /// A success-oriented <see cref="HttpStatusCode"/> such as Created, Accepted, or NoContent.
    /// </value>
    public HttpStatusCode StatusCode { get; }

    /// <summary>
    /// Gets the URI that identifies the location of the related resource, when provided.
    /// </summary>
    /// <value>
    /// A <see cref="Uri"/> representing the resource location, or <see langword="null"/> when no location is associated with the success result.
    /// </value>
    public Uri? Location { get; }

    public bool WithData { get; }
    
    private HttpSuccess(HttpStatusCode statusCode, Uri? location = null, bool withData = false)
    {
        StatusCode = statusCode;
        Location = location;
        WithData = withData;
    }

    /// <summary>
    /// Creates an HTTP success result representing a 201 Created response with the specified resource location.
    /// </summary>
    /// <param name="location">The URI identifying the location of the newly created resource.</param>
    /// <returns>An <see cref="HttpSuccess"/> instance with status code <see cref="HttpStatusCode.Created"/> and the specified location.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="location"/> is <see langword="null"/>.</exception>
    public static HttpSuccess Created(Uri location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return new HttpSuccess(HttpStatusCode.Created, location);
    }

    /// <summary>
    /// Creates an HTTP success result representing a 201 Created response with the specified resource location and indicates that response data should be included.
    /// </summary>
    /// <param name="location">The URI identifying the location of the newly created resource.</param>
    /// <returns>An <see cref="HttpSuccess"/> instance with status code <see cref="HttpStatusCode.Created"/>, the specified location, and data inclusion enabled.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="location"/> is <see langword="null"/>.</exception>
    public static HttpSuccess CreatedWithData(Uri location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return new HttpSuccess(HttpStatusCode.Created, location, withData: true);
    }

    /// <summary>
    /// Creates an HTTP success result representing a 202 Accepted response, optionally with a resource location.
    /// </summary>
    /// <param name="location">The optional URI identifying the location associated with the accepted request.</param>
    /// <returns>An <see cref="HttpSuccess"/> instance with status code <see cref="HttpStatusCode.Accepted"/> and the specified location, if provided.</returns>
    public static HttpSuccess Accepted(Uri? location = null)
    {
        return new HttpSuccess(HttpStatusCode.Accepted, location);
    }

    /// <summary>
    /// Creates an HTTP success result representing a 202 Accepted response that includes response data.
    /// </summary>
    /// <param name="location">The optional URI identifying the location associated with the accepted request.</param>
    /// <returns>An <see cref="HttpSuccess"/> instance with status code <see cref="HttpStatusCode.Accepted"/>, the specified location, and data enabled.</returns>
    public static HttpSuccess AcceptedWithData(Uri? location = null)
    {
        return new HttpSuccess(HttpStatusCode.Accepted, location, withData: true);
    }

    /// <summary>
    /// Creates an HTTP success result representing a 204 No Content response.
    /// </summary>
    /// <returns>An <see cref="HttpSuccess"/> instance with status code <see cref="HttpStatusCode.NoContent"/> and no location.</returns>
    public static HttpSuccess NoContent()
    {
        return new HttpSuccess(HttpStatusCode.NoContent);
    }
}
