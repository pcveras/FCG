using FCG.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace FCG.Api.Middleware;

/// <summary>
/// Converte exceções em respostas ProblemDetails (RFC 7807) e registra a falha com contexto estruturado.
/// Violações de regra de negócio viram 400 com o campo afetado; o restante vira 500 sem expor detalhes internos.
/// </summary>
public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (DomainException exception)
        {
            logger.LogWarning(
                "Regra de negócio violada em {Method} {Path}: {Field} - {Reason}",
                context.Request.Method, context.Request.Path, exception.Field, exception.Message);
            await WriteProblemAsync(context, new ValidationProblemDetails(
                new Dictionary<string, string[]> { [exception.Field] = [exception.Message] })
            {
                Title = "Regra de negócio violada.",
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (BadHttpRequestException exception)
        {
            logger.LogWarning(exception, "Requisição inválida em {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, new ProblemDetails
            {
                Title = "Requisição inválida.",
                Detail = "Verifique o formato do corpo e dos parâmetros enviados.",
                Status = exception.StatusCode
            });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Falha não tratada ao processar {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, new ProblemDetails
            {
                Title = "Ocorreu um erro interno.",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, ProblemDetails problem)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        problem.Instance = context.Request.Path;
        problem.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.Clear();
        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, contentType: "application/problem+json");
    }
}
