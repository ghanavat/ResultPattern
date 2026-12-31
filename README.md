# Ghanavats.ResultPattern

[![NuGet Version](https://img.shields.io/nuget/v/Ghanavats.ResultPattern)](https://www.nuget.org/packages/Ghanavats.ResultPattern)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Ghanavats.ResultPattern)](https://www.nuget.org/packages/Ghanavats.ResultPattern)
[![.NET CI](https://github.com/ghanavat/ResultPattern/actions/workflows/continues_integration.yml/badge.svg)](https://github.com/ghanavat/ResultPattern/actions/workflows/continues_integration.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](src/Ghanavats.ResultPattern/LICENSE)

**One consistent HTTP response contract for ASP.NET Core Minimal APIs and controllers.**

Ghanavats.ResultPattern is an opinionated implementation of the Result Pattern
for .NET, designed for developers building ASP.NET Core APIs.

Return a result from your application service and let the endpoint translate
it into a consistent HTTP response.

Successful responses contain only success-related information. Failures are
represented using ProblemDetails. Your API consumers can handle responses
consistently regardless of how the endpoint was implemented.

No result-specific service registration or additional middleware is required.

[Getting started](#getting-started) ·
[Documentation](src/Ghanavats.ResultPattern/docs/README.md) ·
[NuGet](https://www.nuget.org/packages/Ghanavats.ResultPattern) ·
[Releases](https://github.com/ghanavat/ResultPattern/releases) ·
[Contributing](#contributing)

## Why Ghanavats.ResultPattern?

The library is built around three principles.

### 1. A successful response should communicate success

There is little value in returning empty error collections, null error codes
or unused validation properties when an operation succeeds.

A successful response should be simple and predictable.

```json
{
  "data": {
    "id": 1,
    "name": "Sam"
  },
  "successMessage": "User found."
}
```

### 2. A successful operation doesn't always produce data

An operation can complete successfully without returning a value.

Equally, zero, `false` and an empty string can all be meaningful values.

```csharp
Result<int> reported = Result<int>.Success(0);
Result<int> unreported = Result.Success();

reported.TryGetData(out var count); // true
unreported.TryGetData(out _);       // false
```

Both operations succeeded. Only one supplied a value. You can use that
distinction to [decide when a 201 or 202 includes a body](#choosing-a-success-response).

### 3. API consumers deserve predictable responses

A client application shouldn't need to know whether an endpoint was
implemented using a Minimal API or a controller.

The same service result should produce the same HTTP status code and
response structure across both API styles.

Failures mapped by the library are represented using `ProblemDetails`
or `ValidationProblemDetails`, following the problem details standard
defined in [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457.html).

## Getting started

### Requirements

- .NET 10
- ASP.NET Core

### Installation

```sh
dotnet add package Ghanavats.ResultPattern
```

### Application service

Consider a service responsible for retrieving a user.

```csharp
using Ghanavats.ResultPattern;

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

The service describes the outcome of the operation without having to
decide which HTTP response to return.

### Minimal API

Import `Ghanavats.ResultPattern.Mapping` and use `ToResult()`.

```csharp
app.MapGet("/minimal/users/{id:int}", (int id) =>
    Users.Find(id).ToResult());
```

### Controller

Import `Ghanavats.ResultPattern.Mapping` and `Microsoft.AspNetCore.Mvc`,
then use `ToActionResult(this)`.

```csharp
[ApiController]
[Route("mvc/users")]
public sealed class UsersController : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult Get(int id) =>
        Users.Find(id).ToActionResult(this);
}
```

Both endpoints use the same application service and follow the same
HTTP response conventions.

See the [complete example](src/Ghanavats.ResultPattern/docs/README.md#try-both-api-styles)
for the application setup.

## Consistent HTTP responses

The library provides default HTTP mappings for successful outcomes,
validation failures, missing resources and operational errors.

| Result | Default HTTP status | Response |
| --- | --- | --- |
| `Success` | 200 OK | Success envelope |
| `Invalid` | 400 Bad Request | ValidationProblemDetails |
| `NotFound` | 404 Not Found | ProblemDetails |
| `Error` – Unauthorized | 401 Unauthorized | ProblemDetails |
| `Error` – Forbidden | 403 Forbidden | ProblemDetails |
| `Error` – Conflict | 409 Conflict | ProblemDetails |
| `Error` – BusinessRule | 409 Conflict | ProblemDetails |
| `Error` – RateLimited | 429 Too Many Requests | ProblemDetails |
| `Error` – Unknown | 500 Internal Server Error | ProblemDetails |
| `Error` – DependencyFailure | 502 Bad Gateway | ProblemDetails |
| `Error` – Timeout | 504 Gateway Timeout | ProblemDetails |

### Successful response

`GET /minimal/users/1`

**200 OK**

```json
{
  "data": {
    "id": 1,
    "name": "Sam"
  },
  "successMessage": "User found."
}
```

### Validation failure

`GET /minimal/users/0`

**400 Bad Request**

```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "detail": "Your request is invalid. See the 'errors' property for details.",
  "instance": "/minimal/users/0",
  "traceId": "request-123",
  "errors": {
    "Id": [
      "Id must be positive."
    ]
  }
}
```

The equivalent controller endpoint produces the same response structure,
with its own request path and trace identifier.

The consistency of both mapping implementations is verified through
[automated HTTP response tests](tests/Ghanavats.ResultPattern.Tests/MappingTests/HttpResponseTests.cs).

### Choosing a success response

Starting in 2.5.0, use `HttpSuccess` at the endpoint to choose **201 Created**,
**202 Accepted** or **204 No Content**. Existing calls to `ToResult()` and
`ToActionResult(this)` still return **200 OK** on success.

Suppose a service returns the ID of a newly created user.

```csharp
using Ghanavats.ResultPattern;
using Ghanavats.ResultPattern.Mapping;

var result = Result<int>.Success(41, "User created.");
var location = new Uri("/users/41", UriKind.Relative);
var success = HttpSuccess.CreatedWithData(location);
```

| Endpoint | Return statement |
| --- | --- |
| Minimal API | `return result.ToResult(success);` |
| Controller | `return result.ToActionResult(this, success);` |

Both return **201 Created** with `Location: /users/41` and this JSON body.

```json
{
  "data": 41,
  "successMessage": "User created."
}
```

Choose how much the client needs to receive.

- `HttpSuccess.Created(location)` returns 201 with the same location and an
  empty body, even when the service supplies data.
- `HttpSuccess.Accepted()` and `HttpSuccess.AcceptedWithData()` return 202
  for work queued for later. Both accept an optional location.
- `HttpSuccess.NoContent()` returns 204 with an empty body.

These options apply only to success. Failures keep their usual status and
`ProblemDetails` or `ValidationProblemDetails` response.

## Working with results

The library provides a small set of methods for working with application
outcomes before translating them into HTTP responses.

| Method | Purpose |
| --- | --- |
| `TryGetData` | Retrieve data when it is available. |
| `Map` | Transform available data while preserving the outcome. |
| `Match` | Choose how to handle each possible outcome. |
| `Aggregate` | Collect operational errors and validation failures from multiple results. |
| `ToResult` | Translate a result into a Minimal API response. |
| `ToActionResult` | Translate a result into a controller response. |

### Reading data with TryGetData

`TryGetData` returns `true` only when an operation succeeded and supplied
a non-null value.

```csharp
var result = Users.Find(1);

if (result.TryGetData(out var user))
{
    Console.WriteLine(user.Name);
}
```

A successful result without data returns `false` from `TryGetData`.

| Result | IsSuccess() | TryGetData() |
| --- | --- | --- |
| `Result<int>.Success(0)` | true | true |
| `Result<bool>.Success(false)` | true | true |
| `Result<string>.Success("")` | true | true |
| `Result<string?>.Success(null)` | true | false |
| `Result.Success()` | true | false |
| `Result<int>.NotFound()` | false | false |

### Transforming data with Map

Transform the data contained in a result without manually handling
every possible failure.

```csharp
Result<User> result = Users.Find(1);

Result<string> name = result.Map(user => user.Name);
```

`Map` uses `TryGetData` to determine whether the transformation should run.

When data is unavailable, the transformation is skipped and the original
outcome is preserved, including messages, error classifications and
validation errors.

Transformations can also be chained.

```csharp
var greeting = Users.Find(1)
    .Map(user => user.Name)
    .Map(name => $"Welcome, {name}!");
```

### Handling outcomes with Match

Use `Match` when each outcome requires different behaviour.

```csharp
var message = Users.Find(1).Match(
    onSuccess: result => result.TryGetData(out var user)
        ? $"Welcome, {user.Name}!"
        : "Welcome!",
    onError: _ => "Unable to retrieve the user.",
    onInvalid: _ => "Please check the supplied user ID.",
    onNotFound: _ => "User not found.");

Console.WriteLine(message);
```

`Match` selects a handler based on the status of the result.
`Map` determines whether to transform the data based on its availability.

A successful result without data still invokes the `onSuccess` handler
in `Match`, while `Map` skips the transformation.

### Success without data and HTTP responses

By default, successful results map to HTTP 200 with a consistent
success envelope.

When a typed result contains no data, its `Data` property holds the
default value of the underlying type. For value types, the serialized
response alone may therefore be insufficient to distinguish a missing
value from an explicitly supplied default value.

`CreatedWithData` and `AcceptedWithData` check `TryGetData` for you.
An explicit `0` produces a response body. A missing value leaves the body
empty and preserves the chosen status and any `Location` header.

## Features

- Generic and non-generic results.
- Explicit handling of successful operations with and without data.
- Data transformation and outcome matching.
- Consistent HTTP mapping for Minimal APIs and controllers.
- Optional response bodies for 201 and 202, and support for 204 No Content.
- ProblemDetails and ValidationProblemDetails integration.
- Built-in FluentValidation support.
- Operational error classification through `ErrorKind`.
- Custom problem type URIs.
- Aggregation of operational errors and validation failures.
- Synchronous HTTP mapping and asynchronous mapping wrappers.
- XML documentation and nullable reference type support.

## Documentation

The [package documentation](src/Ghanavats.ResultPattern/docs/README.md)
provides more detailed examples and guidance.

- [Using Minimal APIs and controllers](src/Ghanavats.ResultPattern/docs/README.md#try-both-api-styles)
- [Choosing a result and HTTP status mappings](src/Ghanavats.ResultPattern/docs/README.md#choosing-a-result)
- [Choosing a success response](src/Ghanavats.ResultPattern/docs/README.md#choosing-a-success-response)
- [Reading data with TryGetData](src/Ghanavats.ResultPattern/docs/README.md#reading-data-with-trygetdata)
- [Handling outcomes with Match](src/Ghanavats.ResultPattern/docs/README.md#handling-outcomes-with-match)
- [Transforming data with Map](src/Ghanavats.ResultPattern/docs/README.md#transforming-data-with-map)
- [FluentValidation integration](src/Ghanavats.ResultPattern/docs/README.md#validation)
- [Custom problem types](src/Ghanavats.ResultPattern/docs/README.md#custom-problem-types)
- [Aggregating results](src/Ghanavats.ResultPattern/docs/README.md#aggregation)

## Roadmap

The project aims to remain focused on predictable application outcomes
and consistent HTTP responses across ASP.NET Core API styles.

The following ideas are open for discussion.

- Composition of operations through `Bind`.
- Task-based result mapping.
- Preservation of validation error codes.
- OpenAPI integration.

Future development will be guided by practical use cases, backward
compatibility and feedback from developers using the library.

See the [open issues](https://github.com/ghanavat/ResultPattern/issues)
for current proposals and opportunities to contribute.

## Contributing

Contributions, questions and constructive criticism are welcome.

If you are using Ghanavats.ResultPattern in an application, I would
particularly like to hear about the problems it solves for you and
the situations where it falls short.

Please read the [contributing guidelines](CONTRIBUTING.md) for
development setup, testing expectations and the pull request process.

- [Good first issues](https://github.com/ghanavat/ResultPattern/issues?q=is%3Aissue%20state%3Aopen%20label%3A%22good%20first%20issue%22)
- [Help wanted](https://github.com/ghanavat/ResultPattern/issues?q=is%3Aissue%20state%3Aopen%20label%3A%22help%20wanted%22)

## Licence

Ghanavats.ResultPattern is distributed under the
[MIT Licence](src/Ghanavats.ResultPattern/LICENSE).

## Author

Created and maintained by [Saeed Ghanavat](https://github.com/ghanavat).
