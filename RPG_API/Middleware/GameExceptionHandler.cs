using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Game.Api.Exceptions;

namespace Game.Api.Middleware;

// Vangt exceptions centraal op en maakt er een ProblemDetails-response van
// (standaard JSON-formaat voor fouten: status, title, detail).
public class GameExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<GameExceptionHandler> _logger;

    public GameExceptionHandler(IProblemDetailsService problemDetails, ILogger<GameExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            GameRuleException => (StatusCodes.Status400BadRequest, "Ongeldige actie"),
            _ => (StatusCodes.Status500InternalServerError, "Er ging iets mis op de server")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Onverwachte fout bij {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }

        context.Response.StatusCode = status;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                // Interne foutdetails niet naar buiten lekken bij een 500.
                Detail = status == StatusCodes.Status500InternalServerError
                    ? "Probeer het later opnieuw."
                    : exception.Message
            }
        });
    }
}
