using CaixaMei.Application.Abstracoes;
using CaixaMei.Domain;
using CaixaMei.Domain.Entidades;
using CaixaMei.Domain.Regras;

namespace CaixaMei.Application.Resumos;

public sealed record MesResumo(int Mes, decimal Receitas, decimal Despesas, decimal Saldo);

public sealed record CategoriaResumo(Guid? CategoriaId, string Categoria, decimal Total, decimal Percentual);

public sealed record ResumoMensal(
    int Ano,
    int Mes,
    decimal Receitas,
    decimal Despesas,
    decimal Saldo,
    IReadOnlyList<CategoriaResumo> ReceitasPorCategoria,
    IReadOnlyList<CategoriaResumo> DespesasPorCategoria);

public sealed record LimiteResumo(
    decimal Limite,
    decimal Faturamento,
    decimal Percentual,
    decimal Disponivel,
    decimal Projecao,
    SituacaoLimite Situacao,
    string Mensagem);

public sealed record ResumoAnual(
    int Ano,
    decimal Receitas,
    decimal Despesas,
    decimal Saldo,
    IReadOnlyList<MesResumo> Meses,
    LimiteResumo LimiteMei);

/// <summary>Linha do Relatório Mensal de Receitas Brutas, no formato do modelo oficial.</summary>
public sealed record RelatorioReceitasBrutas(
    int Ano,
    int Mes,
    string? Empresa,
    decimal RevendaComNota,
    decimal RevendaSemNota,
    decimal IndustrializadosComNota,
    decimal IndustrializadosSemNota,
    decimal ServicosComNota,
    decimal ServicosSemNota)
{
    public decimal TotalRevenda => RevendaComNota + RevendaSemNota;
    public decimal TotalIndustrializados => IndustrializadosComNota + IndustrializadosSemNota;
    public decimal TotalServicos => ServicosComNota + ServicosSemNota;
    public decimal TotalGeral => TotalRevenda + TotalIndustrializados + TotalServicos;
}

public sealed class ResumoService(
    ILancamentoRepository lancamentos,
    IPerfilRepository perfis,
    IUsuarioAtual usuario,
    IRelogio relogio,
    LimiteMei limiteMei)
{
    public async Task<ResumoMensal> MensalAsync(int ano, int mes, CancellationToken ct = default)
    {
        ValidarPeriodo(ano, mes);
        var totais = await lancamentos.TotaisPorCategoriaAsync(usuario.Id, ano, mes, ct);

        var receitas = totais.Where(t => t.Tipo == TipoLancamento.Receita).Sum(t => t.Total);
        var despesas = totais.Where(t => t.Tipo == TipoLancamento.Despesa).Sum(t => t.Total);

        return new ResumoMensal(
            ano, mes, receitas, despesas, receitas - despesas,
            PorCategoria(totais, TipoLancamento.Receita, receitas),
            PorCategoria(totais, TipoLancamento.Despesa, despesas));
    }

    public async Task<ResumoAnual> AnualAsync(int ano, CancellationToken ct = default)
    {
        ValidarPeriodo(ano, 1);
        var totais = await lancamentos.TotaisPorMesAsync(usuario.Id, ano, ct);
        var perfil = await perfis.ObterAsync(usuario.Id, ct);

        var meses = Enumerable.Range(1, 12).Select(m =>
        {
            var r = totais.Where(t => t.Mes == m && t.Tipo == TipoLancamento.Receita).Sum(t => t.Total);
            var d = totais.Where(t => t.Mes == m && t.Tipo == TipoLancamento.Despesa).Sum(t => t.Total);
            return new MesResumo(m, r, d, r - d);
        }).ToList();

        var receitas = meses.Sum(m => m.Receitas);
        var despesas = meses.Sum(m => m.Despesas);

        return new ResumoAnual(ano, receitas, despesas, receitas - despesas, meses,
            CalcularLimite(ano, receitas, meses, perfil?.DataAbertura));
    }

    public async Task<RelatorioReceitasBrutas> ReceitasBrutasAsync(int ano, int mes, CancellationToken ct = default)
    {
        ValidarPeriodo(ano, mes);
        var totais = await lancamentos.ReceitasPorNaturezaAsync(usuario.Id, ano, mes, ct);
        var perfil = await perfis.ObterAsync(usuario.Id, ct);

        decimal Soma(NaturezaReceita n, bool nota) =>
            totais.Where(t => t.Natureza == n && t.ComNotaFiscal == nota).Sum(t => t.Total);

        return new RelatorioReceitasBrutas(
            ano, mes, perfil?.NomeEmpresa,
            Soma(NaturezaReceita.RevendaMercadorias, true), Soma(NaturezaReceita.RevendaMercadorias, false),
            Soma(NaturezaReceita.ProdutosIndustrializados, true), Soma(NaturezaReceita.ProdutosIndustrializados, false),
            Soma(NaturezaReceita.PrestacaoServicos, true), Soma(NaturezaReceita.PrestacaoServicos, false));
    }

    private LimiteResumo CalcularLimite(int ano, decimal faturamento, List<MesResumo> meses, DateOnly? abertura)
    {
        var limite = limiteMei.LimiteDoAno(ano, abertura);
        var hoje = relogio.Hoje;
        // A projeção usa só meses já fechados: o mês corrente ainda está pela metade.
        var ultimoMesFechado = ano < hoje.Year ? 12 : ano > hoje.Year ? 0 : hoje.Month - 1;
        var primeiroMes = abertura is { } a && a.Year == ano ? a.Month : 1;

        var projecao = ultimoMesFechado >= primeiroMes
            ? Math.Max(faturamento,
                LimiteMei.Projecao(meses.Select(m => m.Receitas).ToList(), ultimoMesFechado, primeiroMes))
            : faturamento;
        var situacao = LimiteMei.Situacao(faturamento, limite);
        var percentual = limite > 0 ? decimal.Round(faturamento / limite * 100, 1) : 0;

        return new LimiteResumo(limite, faturamento, percentual, Math.Max(0, limite - faturamento),
            projecao, situacao, Mensagem(situacao, projecao, limite));
    }

    private static string Mensagem(SituacaoLimite situacao, decimal projecao, decimal limite) => situacao switch
    {
        SituacaoLimite.Tranquilo when projecao > limite =>
            "Você está dentro do limite, mas no ritmo atual vai ultrapassá-lo até dezembro.",
        SituacaoLimite.Tranquilo => "Faturamento dentro do limite do MEI.",
        SituacaoLimite.Atencao => "Atenção: você já usou mais de 80% do limite anual.",
        SituacaoLimite.ExcedidoDentroDaTolerancia =>
            "Limite ultrapassado em até 20%: você segue MEI este ano, mas paga DAS sobre o excesso e vira ME em janeiro.",
        SituacaoLimite.ExcedidoForaDaTolerancia =>
            "Limite ultrapassado em mais de 20%: o desenquadramento é retroativo a janeiro. Procure um contador.",
        _ => "",
    };

    private static IReadOnlyList<CategoriaResumo> PorCategoria(
        IReadOnlyList<TotalPorCategoria> totais, TipoLancamento tipo, decimal totalTipo) =>
        totais.Where(t => t.Tipo == tipo)
            .OrderByDescending(t => t.Total)
            .Select(t => new CategoriaResumo(
                t.CategoriaId,
                t.Categoria ?? "Sem categoria",
                t.Total,
                totalTipo > 0 ? decimal.Round(t.Total / totalTipo * 100, 1) : 0))
            .ToList();

    private static void ValidarPeriodo(int ano, int mes)
    {
        if (ano is < 2009 or > 2100)
            throw new DomainException("Ano inválido.");
        if (mes is < 1 or > 12)
            throw new DomainException("Mês inválido.");
    }
}
