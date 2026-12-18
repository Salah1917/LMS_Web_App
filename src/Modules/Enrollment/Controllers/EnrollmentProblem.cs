using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Http;

namespace Lms.Modules.Enrollment.Controllers;

/// <summary>Shared ProblemDetails mapping for Enrollment endpoints.</summary>
internal static class EnrollmentProblem
{
    public static Dictionary<string, object?> Extensions(Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error.Metadata is not null)
        {
            foreach (var entry in error.Metadata)
            {
                extensions[entry.Key] = entry.Value;
            }
        }

        return extensions;
    }

    public static int MapStatus(ErrorType type) => type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.PaymentRequired => StatusCodes.Status402PaymentRequired,
        ErrorType.PayloadTooLarge => StatusCodes.Status413PayloadTooLarge,
        _ => StatusCodes.Status500InternalServerError
    };
}
