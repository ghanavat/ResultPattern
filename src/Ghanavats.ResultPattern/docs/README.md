# Ghanavats.ResultPattern

Use `Result<T>` when a service returns a value and `Result` when it has no payload.
Both support success, validation failures, missing resources, and operational errors.
Map the result to HTTP in the endpoint with `ToResult()` for Minimal APIs or
`ToActionResult(this)` for MVC controllers. Both return 200 OK on success by
default. Use `HttpSuccess` to [choose 201, 202 or 204](#choosing-a-success-response).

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

| Factory | Default HTTP status | Response |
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

## Choosing a success response

Starting in 2.5.0, pass an `HttpSuccess` to `result.ToResult(success)` or
`result.ToActionResult(this, success)`. Import `Ghanavats.ResultPattern` for
`HttpSuccess` and `Ghanavats.ResultPattern.Mapping` for the mapping methods.

| Factory | HTTP status | `location` argument | Response body |
| --- | --- | --- | --- |
| `HttpSuccess.Created(location)` | 201 Created | Required | Empty |
| `HttpSuccess.CreatedWithData(location)` | 201 Created | Required | Success envelope when data is available |
| `HttpSuccess.Accepted(location)` | 202 Accepted | Optional | Empty |
| `HttpSuccess.AcceptedWithData(location)` | 202 Accepted | Optional | Success envelope when data is available |
| `HttpSuccess.NoContent()` | 204 No Content | None | Empty |

Supply a relative or absolute `Uri` for `location`. Both API styles write it
to the `Location` header, escaping spaces as `%20`. To omit the header on a
202, call `HttpSuccess.Accepted()` or `HttpSuccess.AcceptedWithData()`.

### Returning 201 Created

Suppose the service created user 41. The endpoint can return the new resource's
location and let the client fetch it later.

```csharp
var result = Result<int>.Success(41, "User created.");
var location = new Uri("/users/41", UriKind.Relative);
return result.ToResult(HttpSuccess.Created(location));
```

The response has status 201, a `Location: /users/41` header and an empty body.
Switch to `HttpSuccess.CreatedWithData(location)` to include the ID and message.

```json
{
  "data": 41,
  "successMessage": "User created."
}
```

### Returning 202 Accepted in both API styles

Suppose a service queues a user import and reports its initial progress as
zero percent. These examples use a fixed result and a URL for checking progress.

For a Minimal API, add this endpoint before `app.Run()` in the example above.

```csharp
app.MapPost("/minimal/users/imports", () =>
{
    var result = Result<int>.Success(0, "Import queued.");
    var location = new Uri("/imports/42", UriKind.Relative);
    return result.ToResult(HttpSuccess.AcceptedWithData(location));
});
```

For a controller, add this action to `UsersController`.

```csharp
[HttpPost("imports")]
public IActionResult StartImport()
{
    var result = Result<int>.Success(0, "Import queued.");
    var location = new Uri("/imports/42", UriKind.Relative);
    return result.ToActionResult(this, HttpSuccess.AcceptedWithData(location));
}
```

Both endpoints return **202 Accepted** with `Location: /imports/42` and this body.

```json
{
  "data": 0,
  "successMessage": "Import queued."
}
```

`CreatedWithData` and `AcceptedWithData` use [`TryGetData`](#reading-data-with-trygetdata)
to decide whether to include the envelope. Explicit values such as `0`, `false`
and `""` count as data.

If the service returns `Result.Success()` or just a message, as in
`Result<string?>.Success(null, "Import queued.")`, the body is empty.
The status and any `Location` header stay the same.

### Returning 204 No Content

For a delete operation, use `result.ToResult(HttpSuccess.NoContent())` or
`result.ToActionResult(this, HttpSuccess.NoContent())`. A successful response
has no body, even if the service returned data.

All five options apply only to successful results. For example, a delete that
returns `Result.NotFound()` still produces a 404 with `ProblemDetails`.
Validation failures still produce a 400 with `ValidationProblemDetails`.
Failures omit the success location.

## Reading data with TryGetData

Starting in 2.2.0, `TryGetData` on `Result<T>` returns `true` only when
the operation succeeded and supplied a non-null value. Inside the `if` block,
the compiler knows that `user` is non-null.

```csharp
var result = Users.Find(1);
if (result.TryGetData(out var user))
{
    Console.WriteLine(user.Name);
}
```

When `TryGetData` returns `false`, it sets the output to `default(T)`. This can
happen on failure or on success without a payload. Use `IsSuccess()` to check
whether the operation succeeded.

| Result | `IsSuccess()` | `TryGetData(out var data)` | `data` |
| --- | --- | --- | --- |
| `Result<int>.Success(0)` | `true` | `true` | `0` |
| `Result<int> result = Result.Success();` | `true` | `false` | `0` |
| `Result<string?>.Success(null)` | `true` | `false` | `null` |
| `Result<int>.NotFound()` | `false` | `false` | `0` |

The first two rows both produce `0`. Only the first returns `true` from
`TryGetData` because the service supplied that zero. Explicit values such as
`false`, `string.Empty`, and `Guid.Empty` also count as data.

## Handling outcomes with Match

Starting in 2.3.0, `Result` and `Result<T>` offer `Match<TResult>`. Supply a handler
for each outcome. `Match` passes the original result to the handler selected by
`Status` and returns the value that handler produces.

For example, a user import can succeed with a count of zero or finish without
reporting a count. Both outcomes call `onSuccess`. Use `TryGetData` inside that
handler to decide whether to include the count in the message.

```csharp
static string DescribeImport(Result<int> result) =>
    result.Match(
        onSuccess: success => success.TryGetData(out var count)
            ? $"Imported {count} users."
            : "Import completed.",
        onError: _ => "Import failed.",
        onInvalid: _ => "Check the rows in the import file.",
        onNotFound: _ => "Import file not found.");

Console.WriteLine(DescribeImport(Result<int>.Success(0))); // Imported 0 users.
Console.WriteLine(DescribeImport(Result.Success()));       // Import completed.
Console.WriteLine(DescribeImport(Result<int>.NotFound())); // Import file not found.
```

In the second call, `Result.Success()` converts implicitly to `Result<int>`
without supplying a count. The status stays `Ok`, so `onSuccess` runs and
`TryGetData` returns `false`.

The compiler infers `TResult` as `string` from the handlers' return values.
Each handler can inspect the full result, including `Kind` for errors and
`ValidationErrorsByField` for validation failures.

All four handlers are required. If any handler is null, `Match` throws
`ArgumentNullException` before invoking any of them. Otherwise, it calls exactly
one handler. If that handler throws, the original exception propagates to the caller.

## Transforming data with Map

Starting in 2.4.0, use `Map<TResult>` to turn a `Result<T>` into a new
`Result<TResult>`. Your function receives the data and returns the new value.
`Map` wraps that value in a successful result and keeps the original success message.

```csharp
static Result<string> FindName(int id) =>
    Users.Find(id).Map(user => user.Name);
```

With the lookup above, `FindName(1)` returns `"Sam"` as its data and keeps the
message `"User found."`. You can pass the result directly to `ToResult()` or
`ToActionResult(this)`. ID `0` still produces HTTP 400 with the original field
errors, and ID `2` still produces HTTP 404.

`Map` uses `TryGetData` to decide whether to call your function. It skips the
function for a success without data and for every failure. The new result keeps
the original status, messages, error kind and field validation errors.

### Chaining transformations

Suppose an import succeeds with an empty list of names. You can report how many
users were imported, but there is no first user to greet.

```csharp
var imported = Result<string[]>.Success([], "Import completed.");

var summary = imported
    .Map(names => names.Length)
    .Map(count => $"Imported {count} users.");

var greeting = imported
    .Map(names => names.FirstOrDefault())
    .Map(name => $"Welcome, {name}!");

Console.WriteLine(summary.TryGetData(out var text)); // True
Console.WriteLine(text);                             // Imported 0 users.
Console.WriteLine(greeting.TryGetData(out _));       // False
Console.WriteLine(greeting.SuccessMessage);          // Import completed.
```

In the first chain, `names.Length` returns `0`. That counts as data, so the next function runs.
In the second chain, `FirstOrDefault()` returns `null`. The result stays successful
without data, so the next `Map` skips the greeting. Calling `Match` on either
result would select `onSuccess`.

Passing a null function to `Map` throws `ArgumentNullException` even when the
result has no data. If your function throws, the original exception propagates
to the caller.

## Working with results before HTTP mapping

Import `Ghanavats.ResultPattern.Helpers` for `IsSuccess()`, `IsError()`, `IsInvalid()`,
and `IsNotFound()`. Inspect `Kind` and `ErrorMessages` for operational errors and
`ValidationErrorsByField` for validation failures.

A value of type `T` implicitly converts to a successful `Result<T>`. Converting a
non-generic `Result` to `Result<T>` preserves status and messages and leaves
`Data` at `default(T)`. The implicit conversion back to `T` reads `Data` without
checking the status or whether a value was supplied.

For asynchronous services, await the service call before using `Map` or converting
the result to HTTP. Both operations run synchronously. `ToResultAsync(success)`
and `ToActionResultAsync(this, success)` accept the same `HttpSuccess` options
and return completed `ValueTask` instances. Omit `success` to keep the default
200 response on success.

Convert the result to HTTP inside the request handler. A mapped failure holds
request-specific data such as the path and trace ID, so avoid caching the HTTP
response object across requests.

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

You can configure success and failure in the same call. For example, a
controller action that changes an email address can return 204 on success
and override the problem type for the email conflict above.

```csharp
return result.ToActionResult(this, HttpSuccess.NoContent(),
    options => options.WithType("https://example.com/problems/email-in-use"));
```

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
