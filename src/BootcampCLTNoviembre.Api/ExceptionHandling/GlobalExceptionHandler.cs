using BootcampCLTNoviembre.Application.Common;
using BootcampCLTNoviembre.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using Serilog;

namespace BootcampCLTNoviembre.Api.ExceptionHandling;

// Convierte cualquier excepción en ProblemDetails sin exponer detalles internos.
internal sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException ex => Validation(ex),
            BadHttpRequestException => Problem(StatusCodes.Status400BadRequest, "Solicitud inválida",
                "El cuerpo de la solicitud no tiene un formato válido."),
            NotFoundException ex => Problem(StatusCodes.Status404NotFound, "No encontrado", ex.Message),
            ConflictException ex => Problem(StatusCodes.Status409Conflict, "Conflicto", ex.Message),
            DomainException ex => Problem(StatusCodes.Status422UnprocessableEntity, "Regla de negocio", ex.Message),
            _ when IsDatabaseUnavailable(exception) => Problem(StatusCodes.Status503ServiceUnavailable,
                "Servicio no disponible", "La base de datos no está disponible. Intentá de nuevo en unos segundos."),
            _ => Problem(StatusCodes.Status500InternalServerError, "Error interno",
                "Ocurrió un error inesperado.")
        };

        var status = problem.Status!.Value;

        // El motivo queda en el evento de la solicitud. Los 5xx se registran además con la excepción completa.
        context.RequestServices.GetRequiredService<IDiagnosticContext>().Set("ErrorDetail", problem.Detail);
        if (status >= 500)
            logger.LogError(exception, "Error {StatusCode} en {Method} {Path}", status, context.Request.Method, context.Request.Path);

        if (status == StatusCodes.Status503ServiceUnavailable)
            context.Response.Headers.RetryAfter = "10";

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static ValidationProblemDetails Validation(ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(e => JsonName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        return new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Datos inválidos",
            Detail = "Uno o más campos no son válidos."
        };
    }

    private static string JsonName(string property) =>
        string.IsNullOrEmpty(property) ? property : char.ToLowerInvariant(property[0]) + property[1..];

    private static bool IsDatabaseUnavailable(Exception? exception)
    {
        for (; exception is not null; exception = exception.InnerException)
        {
            if (exception is NpgsqlException { IsTransient: true } or TimeoutException)
                return true;
        }
        return false;
    }
}
