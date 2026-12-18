using Ordinal.Api.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Ordinal.Api.Middlewares;

public class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            var (status, title, detail) = exception switch
            {
                NotFoundException => (404, "Not Found", exception.Message),
                ConflictException => (409, "Conflict", exception.Message),
                UnauthorizedException => (401, "Unauthorized", exception.Message),
                BadRequestException => (400, "Bad Request", exception.Message),
                PreconditionFailedException => (412, "Precondition Failed", exception.Message),
                PreconditionRequiredException => (428, "Precondition Required", exception.Message),
                _ => (500, "Internal Server Error", "An unexpected error occurred.")
            };

            if (status >= 500)
            {
                logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                logger.LogInformation("Request failed with {StatusCode}: {Message}", status, exception.Message);
            }

            if (context.Response.HasStarted)
            {
                logger.LogWarning("Response already started; cannot write ProblemDetails");
                return;
            }

            context.Response.StatusCode = status;

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path,
                Type = $"https://httpstatuses.io/{status}",
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
