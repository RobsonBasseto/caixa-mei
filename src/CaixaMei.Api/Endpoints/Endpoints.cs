using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using CaixaMei.Application.Abstracoes;
using CaixaMei.Application.Categorias;
using CaixaMei.Application.Lancamentos;
using CaixaMei.Application.Perfil;
using CaixaMei.Application.Resumos;
using CaixaMei.Domain.Entidades;

namespace CaixaMei.Api.Endpoints;

public sealed record SalvarCategoriaRequest(
    [property: Required, StringLength(60, MinimumLength = 2)] string Nome,
    TipoLancamento Tipo);

public sealed record RenomearCategoriaRequest(
    [property: Required, StringLength(60, MinimumLength = 2)] string Nome);

public sealed record SalvarLancamentoRequest(
    TipoLancamento Tipo,
    [property: Required, StringLength(120, MinimumLength = 2)] string Descricao,
    [property: Range(0.01, 99_999_999)] decimal Valor,
    DateOnly Data,
    Guid? CategoriaId,
    NaturezaReceita? Natureza,
    bool ComNotaFiscal = false)
{
    public SalvarLancamento ParaComando() =>
        new(Tipo, Descricao, Valor, Data, CategoriaId, Natureza, ComNotaFiscal);
}

public sealed record SalvarPerfilRequest(
    [property: Required, StringLength(100, MinimumLength = 2)] string NomeEmpresa,
    DateOnly DataAbertura);

public static class Endpoints
{
    public static void MapPerfil(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/perfil").WithTags("Perfil do MEI").RequireAuthorization();

        g.MapGet("/", async (PerfilService s, CancellationToken ct) =>
                await s.ObterAsync(ct) is { } p ? Results.Ok(p) : Results.NoContent())
            .Produces<PerfilDto>().Produces(204)
            .WithSummary("Dados do MEI (nome e data de abertura)");

        g.MapPut("/", (SalvarPerfilRequest r, PerfilService s, CancellationToken ct) =>
                s.SalvarAsync(new PerfilDto(r.NomeEmpresa, r.DataAbertura), ct))
            .WithSummary("Cria ou atualiza os dados do MEI");
    }

    public static void MapCategorias(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/categorias").WithTags("Categorias").RequireAuthorization();

        g.MapGet("/", (CategoriaService s, CancellationToken ct) => s.ListarAsync(ct))
            .WithSummary("Categorias padrão e as criadas pelo usuário");

        g.MapPost("/", async (SalvarCategoriaRequest r, CategoriaService s, CancellationToken ct) =>
            {
                var c = await s.CriarAsync(new SalvarCategoria(r.Nome, r.Tipo), ct);
                return Results.Created($"/categorias/{c.Id}", c);
            })
            .Produces<CategoriaDto>(201)
            .WithSummary("Cria uma categoria");

        g.MapPut("/{id:guid}", (Guid id, RenomearCategoriaRequest r, CategoriaService s, CancellationToken ct) =>
                s.RenomearAsync(id, r.Nome, ct))
            .WithSummary("Renomeia uma categoria do usuário");

        g.MapDelete("/{id:guid}", async (Guid id, CategoriaService s, CancellationToken ct) =>
            {
                await s.RemoverAsync(id, ct);
                return Results.NoContent();
            })
            .WithSummary("Exclui uma categoria sem lançamentos");
    }

    public static void MapLancamentos(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/lancamentos").WithTags("Lançamentos").RequireAuthorization();

        g.MapGet("/", (LancamentoService s, CancellationToken ct,
                    int? ano, int? mes, TipoLancamento? tipo, Guid? categoriaId, string? busca,
                    int pagina = 1, int tamanhoPagina = 50) =>
                s.ListarAsync(new FiltroLancamentos(ano, mes, tipo, categoriaId, busca, pagina, tamanhoPagina), ct))
            .WithSummary("Lista lançamentos com filtros e paginação");

        g.MapGet("/{id:guid}", (Guid id, LancamentoService s, CancellationToken ct) => s.ObterAsync(id, ct))
            .WithSummary("Detalhe de um lançamento");

        g.MapPost("/", async (SalvarLancamentoRequest r, LancamentoService s, CancellationToken ct) =>
            {
                var l = await s.CriarAsync(r.ParaComando(), ct);
                return Results.Created($"/lancamentos/{l.Id}", l);
            })
            .Produces<LancamentoDto>(201)
            .WithSummary("Registra uma receita ou despesa");

        g.MapPut("/{id:guid}", (Guid id, SalvarLancamentoRequest r, LancamentoService s, CancellationToken ct) =>
                s.AtualizarAsync(id, r.ParaComando(), ct))
            .WithSummary("Atualiza um lançamento");

        g.MapDelete("/{id:guid}", async (Guid id, LancamentoService s, CancellationToken ct) =>
            {
                await s.RemoverAsync(id, ct);
                return Results.NoContent();
            })
            .WithSummary("Exclui um lançamento");

        g.MapGet("/exportar.csv", async (int ano, LancamentoService s, CancellationToken ct) =>
            {
                var pt = CultureInfo.GetCultureInfo("pt-BR");
                var csv = new StringBuilder("Data;Tipo;Descrição;Categoria;Natureza;Nota fiscal;Valor\n");
                for (var pagina = 1; ; pagina++)
                {
                    var p = await s.ListarAsync(new FiltroLancamentos(ano, Pagina: pagina,
                        TamanhoPagina: LancamentoService.TamanhoMaximoPagina), ct);
                    foreach (var l in p.Itens)
                        csv.AppendLine(string.Join(';',
                            l.Data.ToString("dd/MM/yyyy"), l.Tipo, Csv(l.Descricao), Csv(l.Categoria ?? ""),
                            NomeNatureza(l.Natureza), l.ComNotaFiscal ? "Sim" : "Não",
                            l.Valor.ToString("0.00", pt)));
                    if (pagina * p.TamanhoPagina >= p.Total)
                        break;
                }
                var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
                return Results.File(bytes, "text/csv; charset=utf-8", $"caixa-mei-{ano}.csv");
            })
            .WithSummary("Exporta os lançamentos do ano em CSV (abre no Excel)");
    }

    public static void MapResumos(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/resumos").WithTags("Resumos").RequireAuthorization();

        g.MapGet("/mensal", (int ano, int mes, ResumoService s, CancellationToken ct) => s.MensalAsync(ano, mes, ct))
            .WithSummary("Receitas, despesas e saldo do mês, por categoria");

        g.MapGet("/anual", (int ano, ResumoService s, CancellationToken ct) => s.AnualAsync(ano, ct))
            .WithSummary("Mês a mês do ano e situação do limite de faturamento do MEI");

        g.MapGet("/receitas-brutas", (int ano, int mes, ResumoService s, CancellationToken ct) =>
                s.ReceitasBrutasAsync(ano, mes, ct))
            .WithSummary("Relatório Mensal de Receitas Brutas (modelo obrigatório do MEI)");
    }

    private static string NomeNatureza(NaturezaReceita? n) => n switch
    {
        NaturezaReceita.RevendaMercadorias => "Revenda de mercadorias",
        NaturezaReceita.ProdutosIndustrializados => "Produtos industrializados",
        NaturezaReceita.PrestacaoServicos => "Prestação de serviços",
        _ => "",
    };

    /// <summary>Escapa um campo de CSV e neutraliza fórmulas (CSV injection).</summary>
    private static string Csv(string valor)
    {
        if (valor.Length > 0 && "=+-@\t\r".Contains(valor[0]))
            valor = "'" + valor;
        return valor.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{valor.Replace("\"", "\"\"")}\"" : valor;
    }
}
