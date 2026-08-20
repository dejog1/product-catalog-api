using System.Net;
using System.Text.Json;
using ProductCatalog.Service.Exceptions;

namespace ProductCatalog.WebApi.Middleware;

/// <summary>
/// Converts business exceptions from the service layer into ProblemDetails
/// responses with the right HTTP status, and stops unexpected exceptions
/// from leaking stack traces to the client.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (statusCode, title) = ex switch
            {
                NotFoundException => (HttpStatusCode.NotFound, ex.Message),
                ConflictException => (HttpStatusCode.Conflict, ex.Message),
                _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.")
            };

            if (statusCode == HttpStatusCode.InternalServerError)
            {
                _logger.LogError(ex, "Unhandled exception while processing {Method} {Path}", context.Request.Method, context.Request.Path);
            }

            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode = (int)statusCode;

            var problem = new
            {
                type = $"https://tools.ietf.org/html/rfc9110#section-{StatusCodeSection(statusCode)}",
                title,
                status = (int)statusCode,
                traceId = context.TraceIdentifier
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
        }
    }

    private static string StatusCodeSection(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.NotFound => "15.5.5",
        HttpStatusCode.Conflict => "15.5.10",
        _ => "15.6.1"
    };
}
