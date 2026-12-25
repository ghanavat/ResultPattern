using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Ghanavats.ResultPattern.Attributes;
using Ghanavats.ResultPattern.Enums;

namespace Ghanavats.ResultPattern.ProblemDetailsHandlers;

internal static class ProblemDetailsTypeResolver
{
    private static readonly Dictionary<ResultStatus, string?> StatusTypes = ReadTypes<ResultStatus>();
    private static readonly Dictionary<ErrorKind, string?> ErrorTypes = ReadTypes<ErrorKind>();

    internal static string? Resolve(ResultStatus status, ErrorKind? kind) =>
        status == ResultStatus.Error
            ? ErrorTypes.GetValueOrDefault(kind ?? ErrorKind.Unknown) ?? ErrorTypes[ErrorKind.Unknown]
            : StatusTypes.GetValueOrDefault(status);

    private static Dictionary<T, string?> ReadTypes<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] T>()
        where T : struct, Enum =>
        Enum.GetValues<T>().ToDictionary(
            value => value,
            value => typeof(T).GetField(value.ToString())?
                .GetCustomAttribute<ProblemDetailsTypeAttribute>()?.ProblemDetailsType);
}
