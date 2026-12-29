# Contributing to Ghanavats.ResultPattern

Thank you for taking an interest in contributing to Ghanavats.ResultPattern.

Whether you have discovered a bug, identified an opportunity for improvement,
or simply have a question about a design decision, your feedback is welcome.

I am particularly interested in hearing from developers using the library
in real-world applications.

## Project philosophy

Ghanavats.ResultPattern is an opinionated implementation of the Result
Pattern designed for ASP.NET Core Minimal APIs and controllers.

Three principles guide its development.

### Successful responses should communicate success

Successful HTTP responses should remain free from error-related metadata,
empty validation collections and unnecessary properties.

### Success and data availability are independent

An operation can succeed without producing data. Equally, default values
such as zero and false can represent meaningful data.

Changes should respect this distinction.

### HTTP responses should be predictable

The same application result should produce consistent HTTP behaviour
across Minimal APIs and controllers.

Failures mapped by the library should follow the ProblemDetails standard.

## Ways to contribute

You don't need to write production code to contribute to this project.

- Report unexpected behaviour.
- Improve documentation and examples.
- Identify missing test cases.
- Review proposed features and design decisions.
- Share your experience using the library.
- Implement an agreed enhancement or bug fix.

If you are looking for somewhere to start, take a look at the following.

- [Good first issues](https://github.com/ghanavat/ResultPattern/issues?q=is%3Aissue%20state%3Aopen%20label%3A%22good%20first%20issue%22)
- [Help wanted](https://github.com/ghanavat/ResultPattern/issues?q=is%3Aissue%20state%3Aopen%20label%3A%22help%20wanted%22)

If you would like to work on an existing issue, leave a comment so
we can coordinate and avoid duplicating work.

## Reporting bugs

Before opening a new issue, please check whether the problem has
already been reported.

Please include enough detail for someone else to reproduce the problem.

- The version of Ghanavats.ResultPattern.
- The .NET version.
- Whether you are using Minimal APIs or controllers, where relevant.
- A minimal example that reproduces the problem.
- The expected behaviour.
- The actual behaviour.

Please remove sensitive information from examples, logs and HTTP responses.

## Proposing a feature

I welcome suggestions that improve the experience of developers
using this library.

Before implementing a new feature or changing the public API,
please open an issue so we can discuss the proposal.

When proposing a feature, consider these questions.

- What problem are you trying to solve?
- How are you currently solving it?
- What would the proposed API look like from a consumer's perspective?
- How would it behave when an operation succeeds without data?
- Would it affect existing consumers?
- Does it apply equally to Minimal APIs and controllers?

Examples of how you would like to use the feature are particularly helpful.

The existence of a feature in another Result Pattern library can be
a useful starting point for discussion. Its inclusion here will depend
on the problem it solves and how well it fits the project's design.

## Getting started with development

### Prerequisites

- Git
- A compatible .NET 10 SDK
- Your preferred C# development environment

See [global.json](global.json) for the SDK requirements.

### Setting up your environment

1. Fork the repository on GitHub.
2. Clone your fork, replacing `YOUR-USERNAME` with your GitHub username.

   ```sh
   git clone https://github.com/YOUR-USERNAME/ResultPattern.git
   cd ResultPattern
   ```

3. Restore dependencies and build the solution.

   ```sh
   dotnet restore
   dotnet build Ghanavats.ResultPattern.sln --configuration Release
   ```

4. Run the test suite.

   ```sh
   dotnet test --solution Ghanavats.ResultPattern.sln --configuration Release
   ```

5. Create a branch for your changes.

   ```sh
   git switch -c your-branch-name
   ```

### Repository structure

| Location | Purpose |
| --- | --- |
| [src/Ghanavats.ResultPattern](src/Ghanavats.ResultPattern) | Library implementation |
| [Mapping](src/Ghanavats.ResultPattern/Mapping) | Minimal API and controller HTTP mapping |
| [Helpers](src/Ghanavats.ResultPattern/Helpers) | Result status helpers |
| [Aggregate](src/Ghanavats.ResultPattern/Aggregate) | Result aggregation |
| [ProblemDetailsHandlers](src/Ghanavats.ResultPattern/ProblemDetailsHandlers) | ProblemDetails handling |
| [tests](tests/Ghanavats.ResultPattern.Tests) | Automated tests |
| [Package documentation](src/Ghanavats.ResultPattern/docs/README.md) | Documentation distributed with the NuGet package |

## Coding guidelines

Please follow the conventions established in the existing codebase.

- Prefer readable and maintainable implementations.
- Keep changes focused on the problem being addressed.
- Respect nullable reference type annotations.
- Provide XML documentation for new public APIs.
- Preserve backward compatibility wherever possible.
- Avoid introducing new dependencies without prior discussion.
- Avoid unrelated refactoring and formatting changes.

The solution has nullable reference types enabled and treats most
compiler warnings as errors.

Changes to public method signatures, implicit conversions, default
HTTP mappings and serialized response structures require particular
care because existing consumers may depend on their behaviour.

## Testing expectations

Tests should describe observable behaviour from a consumer's perspective.

When fixing a bug, include a regression test that demonstrates the
original problem wherever practical.

When introducing new functionality, consider the scenarios relevant
to your change.

- Successful results containing data.
- Successful results without data.
- Explicit default values, including zero and false.
- Null values.
- Operational errors.
- Validation failures.
- Missing resources.
- Preservation of existing result details.
- Invalid arguments and exception behaviour.

### HTTP mapping changes

Changes affecting HTTP responses should consider both Minimal APIs
and controllers.

Where applicable, verify the HTTP status code, content type and
serialized response body.

The existing [HTTP response tests](tests/Ghanavats.ResultPattern.Tests/MappingTests/HttpResponseTests.cs)
demonstrate how the project verifies consistency across both API styles.

### Documentation changes

Documentation improvements are welcome independently of code changes.

Please ensure that examples reflect the current public API and that
any described behaviour is accurate.

## Submitting a pull request

Keep pull requests small enough to review and focused on a single
problem wherever practical.

Before submitting a pull request, please check the following.

- [ ] The change addresses the intended problem.
- [ ] The solution builds successfully.
- [ ] Existing tests pass.
- [ ] Relevant tests have been added or updated.
- [ ] Documentation has been updated where appropriate.
- [ ] Backward compatibility has been considered.
- [ ] Unrelated changes have been excluded.

Include a short explanation of the problem, your approach and any
design decisions that would help with the review.

Please reference the related issue where one exists.

## Review process

Pull requests will be reviewed with particular attention to correctness,
maintainability, backward compatibility and alignment with the project's
design principles.

I may suggest alternative approaches or ask questions about your
implementation during the review.

Constructive technical disagreement is welcome. Good engineering
decisions benefit from being challenged.

## Thank you

Every contribution, however small, helps improve the library and the
experience of developers using it.

Thank you for taking the time to contribute.

Saeed
