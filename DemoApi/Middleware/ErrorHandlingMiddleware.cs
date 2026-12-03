using System.ComponentModel.DataAnnotations;
using DemoApi.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace DemoApi.Middleware;

public class ErrorHandlingMiddleware(
    RequestDelegate next,
    ILogger<ErrorHandlingMiddleware> logger,
    IHostEnvironment environment,
    IProblemDetailsService problemDetails)
{
    public const string ErrorDetailItemKey = "ApiErrorDetail";

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);

            if (!context.Response.HasStarted && context.Response.StatusCode >= StatusCodes.Status400BadRequest)
            {
                await WriteStatusErrorAsync(context);
            }
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            logger.LogWarning(exception, "Response already started for {Method} {Path}", context.Request.Method, context.Request.Path);
            return;
        }

        var problem = exception switch
        {
            RequestValidationException validationEx => new HttpValidationProblemDetails(validationEx.Errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = validationEx.Message
            },
            ValidationException dataAnnotationEx => new HttpValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["request"] = [dataAnnotationEx.Message]
                })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = dataAnnotationEx.Message
            },
            BadHttpRequestException badRequestEx => new ProblemDetails
            {
                Status = badRequestEx.StatusCode,
                Title = ReasonPhrases.GetReasonPhrase(badRequestEx.StatusCode),
                Detail = badRequestEx.Message
            },
            ArgumentException argEx => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = argEx.Message
            },
            KeyNotFoundException notFoundEx => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = notFoundEx.Message
            },
            UnauthorizedAccessException => new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "Access denied."
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred."
            }
        };

        var statusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled error on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning("Request error ({StatusCode}) on {Method} {Path}: {Message}",
                statusCode, context.Request.Method, context.Request.Path, exception.Message);
        }

        context.Response.StatusCode = statusCode;

        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = problem
        });
    }

    private async Task WriteStatusErrorAsync(HttpContext context)
    {
        var statusCode = context.Response.StatusCode;
        var detail = context.Items.TryGetValue(ErrorDetailItemKey, out var value) && value is string message
            ? message
            : ReasonPhrases.GetReasonPhrase(statusCode);

        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = ReasonPhrases.GetReasonPhrase(statusCode),
                Detail = detail
            }
        });
    }
}
