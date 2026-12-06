using System.Security.Claims;
using CaixaMei.Application;
using CaixaMei.Application.Abstracoes;
using CaixaMei.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CaixaMei.Api.Infra;

public sealed class UsuarioAtualHttp(IHttpContextAccessor accessor) : IUsuarioAtual
{
    public string Id =>
        accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();
}

/// <summary>Converte exceções de negócio em ProblemDetails (400/404).</summary>
public sealed class TratadorDeErros(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (status, titulo) = ex switch
        {
            DomainException => (StatusCodes.Status400BadRequest, "Regra de negócio violada"),
            NaoEncontradoException => (StatusCodes.Status404NotFound, "Não encontrado"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Não autenticado"),
            _ => (0, ""),
        };
        if (status == 0)
            return false;

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = ex,
            ProblemDetails = { Status = status, Title = titulo, Detail = ex.Message },
        });
    }
}

/// <summary>Descreve a API e o esquema Bearer no documento OpenAPI.</summary>
public sealed class DocumentoOpenApi : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument doc, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        doc.Info = new OpenApiInfo
        {
            Title = "Caixa MEI API",
            Version = "v1",
            Description = "Controle financeiro para Microempreendedor Individual: lançamentos, " +
                          "resumos, limite anual do MEI e relatório mensal de receitas brutas.\n\n" +
                          "Autentique em `POST /auth/login` e envie o `accessToken` como `Bearer`.",
        };
        doc.Components ??= new OpenApiComponents();
        doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Token obtido em /auth/login",
        };
        return Task.CompletedTask;
    }
}
