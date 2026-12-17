using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace OrderProcessor.Exceptions;

public sealed class OrderExceptionHandler(ILogger<OrderExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Invalid request"),
            JsonException => (StatusCodes.Status400BadRequest, "Invalid request"),
            OrderNotFoundException => (StatusCodes.Status404NotFound, "Order not found"),
            OrderCannotBeProcessedException => (StatusCodes.Status409Conflict, "Order cannot be processed"),
            NodeRedIntegrationException => (StatusCodes.Status502BadGateway, "Order evaluation failed"),
            OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested =>
                (499, "Request cancelled"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception while processing an order");
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = statusCode switch
                {
                    >= StatusCodes.Status500InternalServerError =>
                        "An unexpected error occurred.",
                    _ => exception.Message
                }
            },
            cancellationToken);
        return true;
    }
}
