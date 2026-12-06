namespace CaixaMei.Domain.Regras;

public enum SituacaoLimite
{
    /// <summary>Abaixo de 80% do limite.</summary>
    Tranquilo,

    /// <summary>Entre 80% e 100% do limite.</summary>
    Atencao,

    /// <summary>Até 20% acima do limite: continua MEI no ano, mas paga DAS sobre o excesso.</summary>
    ExcedidoDentroDaTolerancia,

    /// <summary>Mais de 20% acima do limite: desenquadramento retroativo a janeiro.</summary>
    ExcedidoForaDaTolerancia,
}

/// <summary>
/// Regras do teto de faturamento do MEI (LC 123/2006, art. 18-A).
/// O teto anual é configurável porque muda por lei (R$ 81.000 em 2026).
/// </summary>
public sealed class LimiteMei(decimal tetoAnual)
{
    public const decimal Tolerancia = 0.20m;

    public decimal TetoAnual { get; } = tetoAnual > 0
        ? tetoAnual
        : throw new ArgumentOutOfRangeException(nameof(tetoAnual));

    /// <summary>
    /// No ano de abertura o limite é proporcional: (teto / 12) por mês de atividade,
    /// contando o mês da abertura.
    /// </summary>
    public decimal LimiteDoAno(int ano, DateOnly? dataAbertura)
    {
        if (dataAbertura is null || dataAbertura.Value.Year < ano)
            return TetoAnual;
        if (dataAbertura.Value.Year > ano)
            return 0;
        var mesesAtivos = 12 - dataAbertura.Value.Month + 1;
        return decimal.Round(TetoAnual / 12 * mesesAtivos, 2);
    }

    public static SituacaoLimite Situacao(decimal faturamento, decimal limite)
    {
        if (limite <= 0)
            return faturamento > 0 ? SituacaoLimite.ExcedidoForaDaTolerancia : SituacaoLimite.Tranquilo;
        if (faturamento > limite * (1 + Tolerancia))
            return SituacaoLimite.ExcedidoForaDaTolerancia;
        if (faturamento > limite)
            return SituacaoLimite.ExcedidoDentroDaTolerancia;
        if (faturamento >= limite * 0.8m)
            return SituacaoLimite.Atencao;
        return SituacaoLimite.Tranquilo;
    }

    /// <summary>
    /// Projeção simples do faturamento no fim do ano: média dos meses já fechados
    /// (até <paramref name="mesAtual"/>) multiplicada pelos meses de atividade.
    /// </summary>
    public static decimal Projecao(IReadOnlyList<decimal> receitasPorMes, int mesAtual, int primeiroMesAtivo = 1)
    {
        if (receitasPorMes.Count != 12)
            throw new ArgumentException("Informe as receitas dos 12 meses.", nameof(receitasPorMes));
        mesAtual = Math.Clamp(mesAtual, 1, 12);
        primeiroMesAtivo = Math.Clamp(primeiroMesAtivo, 1, 12);
        if (mesAtual < primeiroMesAtivo)
            return 0;

        var mesesDecorridos = mesAtual - primeiroMesAtivo + 1;
        var acumulado = receitasPorMes.Skip(primeiroMesAtivo - 1).Take(mesesDecorridos).Sum();
        var mesesAtivos = 12 - primeiroMesAtivo + 1;
        return decimal.Round(acumulado / mesesDecorridos * mesesAtivos, 2);
    }
}
