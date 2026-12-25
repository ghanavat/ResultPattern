# Ghanavats.ResultPattern

Use `Result<T>` when a service returns a value and `Result` when it has no payload.
Both support success, validation failures, missing resources, and operational errors.
Map the result to HTTP in the endpoint with `ToResult()` for Minimal APIs or
`ToActionResult(this)` for MVC controllers.

## Try both API styles

In a .NET 10 ASP.NET Core project, install the package.

```sh
dotnet add package Ghanavats.ResultPattern
```

The following `Program.cs` exposes the same lookup through both API styles.

```csharp
using Ghanavats.ResultPattern;
using Ghanavats.ResultPattern.Mapping;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
var app = builder.Build();

app.MapGet("/minimal/users/{id:int}", (int id) => Users.Find(id).ToResult());
app.MapControllers();
app.Run();

[ApiController]
[Route("mvc/users")]
public sealed class UsersController : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult Get(int id) => Users.Find(id).ToActionResult(this);
}

public record User(int Id, string Name);

public static class Users
{
    public static Result<User> Find(int id)
    {
        if (id <= 0)
        {
            return Result<User>.Invalid(new Dictionary<string, string[]>
            {
                ["Id"] = ["Id must be positive."]
            });
        }

        return id == 1
            ? Result<User>.Success(new User(1, "Sam"), "User found.")
            : Result<User>.NotFound();
    }
}
```

A GET request to `/minimal/users/1` or `/mvc/users/1` returns HTTP 200 with the same JSON.

```json
{
  "data": { "id": 1, "name": "Sam" },
  "successMessage": "User found."
}
```

Try ID `2` for a 404, or ID `0` for a 400 with field errors. For example,
`/minimal/users/0` returns an `application/problem+json` response like this.

```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "detail": "Your request is invalid. See the 'errors' property for details.",
  "instance": "/minimal/users/0",
  "traceId": "request-123",
  "errors": { "Id": ["Id must be positive."] }
}
```

## Choosing a result

| Factory | HTTP status | Response |
| --- | --- | --- |
| `Result<T>.Success(data, message)` | 200 | `data` and `successMessage`. The message defaults to an empty string. |
| `Result.Success()` | 200 | `data` is null and `successMessage` is an empty string. |
| `Invalid(errors)` | 400 | `ValidationProblemDetails` with an array of messages for each field |
| `NotFound()` | 404 | `ProblemDetails` for a missing resource |
| `Error(message, kind)` | Depends on `kind` | `ProblemDetails` with the supplied message in `detail` |

The failure factories are available on both result types. Only pass messages suitable
for clients to `Error` and `Invalid`. Log internal exception details separately.

Import `Ghanavats.ResultPattern.Enums` to supply an `ErrorKind`.

| ErrorKind | HTTP status |
| --- | --- |
| `Unknown` (default) | 500 |
| `Unauthorized` | 401 |
| `Forbidden` | 403 |
| `Conflict`, `BusinessRule` | 409 |
| `RateLimited` | 429 |
| `DependencyFailure` | 502 |
| `Timeout` | 504 |

## Working with results before HTTP mapping

Import `Ghanavats.ResultPattern.Helpers` for `IsSuccess()`, `IsError()`, `IsInvalid()`,
and `IsNotFound()`. Inspect `Kind` and `ErrorMessages` for operational errors and
`ValidationErrorsByField` for validation failures.

```csharp
var result = Users.Find(1);
if (result.IsSuccess())
{
    Console.WriteLine(result.Data.Name);
}
```

A value of type `T` implicitly converts to a successful `Result<T>`. Converting a
non-generic `Result` to `Result<T>` preserves status and messages and leaves
`Data` at `default(T)`. The implicit conversion back to `T` reads `Data` without
checking the status. Check the outcome before using the payload.

For asynchronous services, await the service call and map the resulting value.
The mapping runs synchronously. `ToResultAsync()` and `ToActionResultAsync(this)`
also provide completed `ValueTask` wrappers.

Map inside the request handler. A mapped failure holds request-specific data
such as the path and trace ID, so avoid caching the HTTP response object across requests.

## Validation

Pass a dictionary as in the lookup example, or use a FluentValidation
`ValidationResult` directly. Messages for the same field stay in order.

```csharp
var validation = await validator.ValidateAsync(request);
if (!validation.IsValid)
    return Result<User>.Invalid(validation);
```

## Custom problem types

The default type URI identifies the HTTP failure. Supply a callback to override
it for a single response. The callback runs only for failures and works with the
synchronous and asynchronous mapping methods.

```csharp
var result = Result.Error("Email already registered.", ErrorKind.Conflict);
var response = result.ToResult(options =>
    options.WithType("https://example.com/problems/email-in-use"));
```

The controller equivalent is
`result.ToActionResult(this, options => options.WithType(uri))`.
The override leaves the status, detail, validation errors, and original result unchanged.

## Aggregation

`Result.Aggregate` groups operational errors and validation failures by status.
It ignores successes and missing resources. Groups and entries keep their input
order, including repeated messages and repeated field names.

```csharp
var groups = Result.Aggregate(
    Result.Error("Email already registered.", ErrorKind.Conflict),
    Result.Success(),
    Result.Invalid(new Dictionary<string, string[]> { ["Name"] = ["Required."] }),
    Result.NotFound());
```

The first group has status `Error` and one entry in `Messages`. The second has
status `Invalid` and one field in `ValidationErrorsPair`. The other collection in
each group is empty.
