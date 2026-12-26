[![.NET CI pipeline](https://github.com/ghanavat/ResultPattern/actions/workflows/continues_integration.yml/badge.svg)](https://github.com/ghanavat/ResultPattern/actions/workflows/continues_integration.yml)

[![Publish to NuGet Org](https://github.com/ghanavat/ResultPattern/actions/workflows/pack_publish.yml/badge.svg?branch=main)](https://github.com/ghanavat/ResultPattern/actions/workflows/pack_publish.yml)

# Ghanavats.ResultPattern

Return a typed value, a validation failure, a missing resource, or an operational error from a .NET service.
Map the same result to an ASP.NET Core Minimal API or controller response at the endpoint.

```sh
dotnet add package Ghanavats.ResultPattern
```

The package targets .NET 10 and includes FluentValidation support. No result-specific service registration is required.

```csharp
using Ghanavats.ResultPattern;
using Ghanavats.ResultPattern.Mapping;

public static class Users
{
    public static Result<string> Find(int id) =>
        id == 1 ? Result<string>.Success("Sam") : Result<string>.NotFound();
}
```

In a Minimal API, return an `IResult`.

```csharp
app.MapGet("/users/{id:int}", (int id) => Users.Find(id).ToResult());
```

In a controller, return an `IActionResult`.

```csharp
[HttpGet("users/{id:int}")]
public IActionResult Get(int id) => Users.Find(id).ToActionResult(this);
```

Both endpoints return the same JSON envelope on success and problem details on failure.
The [package guide](src/Ghanavats.ResultPattern/docs/README.md) includes a complete example,
status codes, validation, problem type overrides, and aggregation.

## Reading data with TryGetData

Starting in 2.2.0, use `TryGetData` when you need the value returned by a service.
It returns `true` only when the operation succeeded and supplied a non-null value.

```csharp
if (Users.Find(1).TryGetData(out var name))
{
    Console.WriteLine($"Hello, {name}!");
}
```

A successful operation can return no data, so `TryGetData` can return `false` even
when `IsSuccess()` returns `true`. See how to
[distinguish a returned zero from a missing value](src/Ghanavats.ResultPattern/docs/README.md#reading-data-with-trygetdata).

## Working on the library

Run the tests from the repository root with the .NET 10 SDK.

```sh
dotnet test Ghanavats.ResultPattern.sln --configuration Release
```
