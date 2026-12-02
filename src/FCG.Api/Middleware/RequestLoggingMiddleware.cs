using System.Diagnostics;
using System.Security.Claims;

namespace FCG.Api.Middleware;

/// <summary>
/// Registra cada requisição com propriedades estruturadas (método, rota, status, duração, usuário e traceId).
/// O cabeçalho X-Correlation-ID é aceito ou gerado e devolvido na resposta.
/// </summary>
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public const string CorrelationHeader = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[CorrelationHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId) || correlationId.Length > 64)
        {
            correlationId = context.TraceIdentifier;
        }
        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationHeader] = correlationId;
            return Task.CompletedTask;
        });

        using var scope = logger.BeginScope("CorrelationId:{CorrelationId}", correlationId);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";
            var level = context.Response.StatusCode >= 500 ? LogLevel.Error
                : context.Response.StatusCode >= 400 ? LogLevel.Warning
                : LogLevel.Information;
            logger.Log(level,
                "HTTP {Method} {Path} respondeu {StatusCode} em {ElapsedMs} ms (usuário {UserId})",
                context.Request.Method,
                context.Request.Path.Value,
                context.Response.StatusCode,
                Math.Round(stopwatch.Elapsed.TotalMilliseconds, 1),
                userId);
        }
    }
}
