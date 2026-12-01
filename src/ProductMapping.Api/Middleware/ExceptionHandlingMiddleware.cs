
using System.Net;
using System.Text.Json;
using ProductMapping.Application.Exceptions;

namespace ProductMapping.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (PosProductNotFoundException ex)
        {
            await HandleExceptionAsync(
                context,
                HttpStatusCode.UnprocessableEntity,
                "POS_PRODUCT_NOT_FOUND",
                ex.Message);
        }
        catch (PosProductInactiveException ex)
        {
            await HandleExceptionAsync(
                context,
                HttpStatusCode.UnprocessableEntity,
                "POS_PRODUCT_INACTIVE",
                ex.Message);
        }
        catch (NotFoundException ex)
        {
            await HandleExceptionAsync(
                context,
                HttpStatusCode.NotFound,
                "MAPPING_NOT_FOUND",
                ex.Message);
        }
        catch (ConflictException ex)
        {
            await HandleExceptionAsync(
                context,
                HttpStatusCode.Conflict,
                "DUPLICATE_MAPPING",
                ex.Message);
        }
        catch (ArgumentException ex)
        {
            await HandleExceptionAsync(
                context,
                HttpStatusCode.BadRequest,
                "VALIDATION_ERROR",
                ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred.");

            await HandleExceptionAsync(
                context,
                HttpStatusCode.InternalServerError,
                "INTERNAL_SERVER_ERROR",
                "An unexpected error occurred.");
        }
    }

    private static async Task HandleExceptionAsync(
        HttpContext context,
        HttpStatusCode statusCode,
        string errorCode,
        string message)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = new
        {
            errorCode,
            message
        };

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(response));
    }
}
