using Deskizr.Application.Shared.Domain;
using LanguageExt;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Deskizr.Host.TicketDesk.Api;

public static class ApiErrorMapping
{
    /// <summary>The answer of a use case: the caller's result on success, problem details with the status of the error's kind otherwise.</summary>
    public static IActionResult ToActionResult<T>(this Either<Error, T> result, ControllerBase controller, Func<T, IActionResult> success)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(success);
        return result.Match(success, error => controller.Problem(statusCode: StatusOf(error.Kind), title: error.Message));
    }

    /// <summary>
    /// The answer of a form's use case: as <see cref="ToActionResult{T}"/>, but an invalid error answers 400 with each line of its message
    /// as a message of the form, as the original's <c>AddErrors</c> adds each of an <c>IdentityResult</c>'s errors to the model state; a
    /// message of the error's field, when it names one, as the original's <c>ModelState.AddModelError</c> of a field. An error that names
    /// several fields, one per line, pairs each with the message on the same line (Edit's two durations, P-013).
    /// </summary>
    public static IActionResult ToFormResult<T>(this Either<Error, T> result, ControllerBase controller, Func<T, IActionResult> success)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(success);
        return result.Match(success, error =>
        {
            if (error.Kind != ErrorKind.Invalid)
            {
                return controller.Problem(statusCode: StatusOf(error.Kind), title: error.Message);
            }

            var fields = (error.Field ?? string.Empty).Split('\n');
            var messages = error.Message.Split('\n');
            for (var line = 0; line < messages.Length; line++)
            {
                controller.ModelState.AddModelError(fields.Length > 1 ? fields[line] : fields[0], messages[line]);
            }

            return controller.ValidationProblem(controller.ModelState);
        });
    }

    public static int StatusOf(ErrorKind kind) => kind switch
    {
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Invalid => StatusCodes.Status400BadRequest,
        ErrorKind.Conflict => StatusCodes.Status409Conflict,
        ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "An error kind outside BR-9."),
    };
}

/// <summary>An unexpected exception answers 500 as problem details without detail, and is logged (BR-9). No exception text reaches the caller.</summary>
public sealed partial class UnexpectedExceptionHandler(ILogger<UnexpectedExceptionHandler> logger, IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        LogUnexpected(logger, exception);
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = StatusCodes.Status500InternalServerError, Title = "An unexpected error occurred." },
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "An unexpected exception reached the API.")]
    private static partial void LogUnexpected(ILogger logger, Exception exception);
}
