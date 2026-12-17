using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Order_Management_System.Exceptions
{
    /// <summary>
    /// Turns every unhandled exception into an RFC 7807 problem+json response so that
    /// all errors share the same shape. Unknown exceptions never leak details (500).
    /// </summary>
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            ProblemDetails problem;

            switch (exception)
            {
                case BadRequestException { Errors: { Count: > 0 } errors } bad:
                    problem = new ValidationProblemDetails(errors)
                    {
                        Status = bad.StatusCode,
                        Title = bad.Title,
                        Detail = bad.Message
                    };
                    break;

                case AppException app:
                    problem = new ProblemDetails
                    {
                        Status = app.StatusCode,
                        Title = app.Title,
                        Detail = app.Message
                    };
                    break;

                case DbUpdateConcurrencyException:
                    problem = new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Title = "Conflict",
                        Detail = "The data was changed by another request. Please retry."
                    };
                    break;

                default:
                    _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                        httpContext.Request.Method, httpContext.Request.Path);
                    problem = new ProblemDetails
                    {
                        Status = StatusCodes.Status500InternalServerError,
                        Title = "Internal Server Error",
                        Detail = "An unexpected error occurred."
                    };
                    break;
            }

            problem.Instance = httpContext.Request.Path;
            httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            httpContext.Response.ContentType = "application/problem+json";
            await JsonSerializer.SerializeAsync(
                httpContext.Response.Body, problem, problem.GetType(), cancellationToken: cancellationToken);
            return true;
        }
    }
}
