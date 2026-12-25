using Ghanavats.ResultPattern.Attributes;

namespace Ghanavats.ResultPattern.Enums;

public enum ResultStatus
{
    Ok = 0,
    Error,
    [ProblemDetailsType("https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.5")] NotFound,
    [ProblemDetailsType("https://datatracker.ietf.org/doc/html/rfc9110#section-15.5.1")] Invalid
}
