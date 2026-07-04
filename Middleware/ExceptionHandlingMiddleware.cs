using System.Net;
using System.Text.Json;

namespace AspNetCoreAIMemory.Middleware;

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
        catch (Npgsql.NpgsqlException ex)
        {
            _logger.LogError(ex, "PostgreSQL unavailable");
            await WriteErrorResponse(context, HttpStatusCode.ServiceUnavailable, "Storage service unavailable");
        }
        catch (StackExchange.Redis.RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis unavailable");
            await WriteErrorResponse(context, HttpStatusCode.ServiceUnavailable, "Cache service unavailable");
        }
        catch (HttpRequestException ex) when (ex.Message.Contains("OpenAI"))
        {
            _logger.LogError(ex, "OpenAI API failure");
            await WriteErrorResponse(context, HttpStatusCode.BadGateway, "AI service temporarily unavailable");
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Resource not found");
            await WriteErrorResponse(context, HttpStatusCode.NotFound, ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Bad request");
            await WriteErrorResponse(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            await WriteErrorResponse(context, HttpStatusCode.InternalServerError, "An unexpected error occurred");
        }
    }

    private static async Task WriteErrorResponse(HttpContext context, HttpStatusCode statusCode, string message)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = new { error = message, code = (int)statusCode };
        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}