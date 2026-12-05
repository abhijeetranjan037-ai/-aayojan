using System.Net;
using System.Text.Json;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;

namespace EventManagement.API.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = (int)HttpStatusCode.InternalServerError;
        var message = "An unexpected error occurred.";
        IDictionary<string, string[]>? errors = null;

        if (exception is AppException appEx)
        {
            statusCode = appEx.StatusCode;
            message = appEx.Message;
            errors = appEx.Errors;
            logger.LogWarning(
                "Handled application exception ({StatusCode}, {ErrorCode}): {Message}",
                statusCode,
                appEx.ErrorCode,
                appEx.Message);
        }
        else
        {
            logger.LogError(exception, "Unhandled exception while processing {Path}", context.Request.Path);
            if (environment.IsDevelopment())
            {
                message = exception.Message;
            }
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var response = ApiResponse<object>.Fail(message, errors);
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
