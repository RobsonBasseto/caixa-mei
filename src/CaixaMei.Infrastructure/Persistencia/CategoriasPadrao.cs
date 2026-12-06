using CaixaMei.Domain.Entidades;

namespace CaixaMei.Infrastructure.Persistencia;

/// <summary>Categorias disponíveis para todo usuário. Ids fixos para o seed ser estável.</summary>
public static class CategoriasPadrao
{
    public static readonly Categoria[] Todas =
    [
        Categoria.Padrao(Guid.Parse("8f1c0b52-0001-4c3e-9a10-000000000001"), "Vendas", TipoLancamento.Receita),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0001-4c3e-9a10-000000000002"), "Serviços prestados", TipoLancamento.Receita),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0001-4c3e-9a10-000000000003"), "Outras receitas", TipoLancamento.Receita),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0002-4c3e-9a10-000000000001"), "DAS", TipoLancamento.Despesa),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0002-4c3e-9a10-000000000002"), "Fornecedores", TipoLancamento.Despesa),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0002-4c3e-9a10-000000000003"), "Aluguel", TipoLancamento.Despesa),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0002-4c3e-9a10-000000000004"), "Internet e telefone", TipoLancamento.Despesa),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0002-4c3e-9a10-000000000005"), "Marketing", TipoLancamento.Despesa),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0002-4c3e-9a10-000000000006"), "Transporte", TipoLancamento.Despesa),
        Categoria.Padrao(Guid.Parse("8f1c0b52-0002-4c3e-9a10-000000000007"), "Outras despesas", TipoLancamento.Despesa),
    ];
}
