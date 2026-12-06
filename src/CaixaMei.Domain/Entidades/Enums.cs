namespace CaixaMei.Domain.Entidades;

public enum TipoLancamento
{
    Receita = 1,
    Despesa = 2,
}

/// <summary>
/// Natureza da receita, na mesma divisão do Relatório Mensal de Receitas Brutas do MEI.
/// </summary>
public enum NaturezaReceita
{
    RevendaMercadorias = 1,
    ProdutosIndustrializados = 2,
    PrestacaoServicos = 3,
}
