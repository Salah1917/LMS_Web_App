using Lms.SharedKernel.Common;
using Microsoft.AspNetCore.Http;

namespace Lms.Modules.Payments.Controllers;

/// <summary>Shared ProblemDetails mapping for Payments endpoints.</summary>
internal static class PaymentsProblem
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
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.PaymentRequired => StatusCodes.Status402PaymentRequired,
        _ => StatusCodes.Status500InternalServerError
    };
}
