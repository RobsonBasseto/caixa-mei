using CaixaMei.Domain.Entidades;

namespace CaixaMei.Application.Abstracoes;

public interface IUsuarioAtual
{
    string Id { get; }
}

public interface IRelogio
{
    DateOnly Hoje { get; }
}

public interface IUnitOfWork
{
    Task SalvarAsync(CancellationToken ct = default);
}

public interface ICategoriaRepository
{
    /// <summary>Categorias padrão + categorias do usuário.</summary>
    Task<IReadOnlyList<Categoria>> ListarAsync(string usuarioId, CancellationToken ct = default);

    /// <summary>Devolve a categoria se for padrão ou do usuário.</summary>
    Task<Categoria?> ObterAsync(Guid id, string usuarioId, CancellationToken ct = default);

    Task<bool> EmUsoAsync(Guid id, CancellationToken ct = default);
    void Adicionar(Categoria categoria);
    void Remover(Categoria categoria);
}

public sealed record FiltroLancamentos(
    int? Ano = null,
    int? Mes = null,
    TipoLancamento? Tipo = null,
    Guid? CategoriaId = null,
    string? Busca = null,
    int Pagina = 1,
    int TamanhoPagina = 50);

public sealed record TotalMensal(int Mes, TipoLancamento Tipo, decimal Total);

public sealed record TotalPorCategoria(Guid? CategoriaId, string? Categoria, TipoLancamento Tipo, decimal Total);

public sealed record TotalPorNatureza(NaturezaReceita Natureza, bool ComNotaFiscal, decimal Total);

public interface ILancamentoRepository
{
    Task<(IReadOnlyList<Lancamento> Itens, int Total)> ListarAsync(
        string usuarioId, FiltroLancamentos filtro, CancellationToken ct = default);

    Task<Lancamento?> ObterAsync(Guid id, string usuarioId, CancellationToken ct = default);
    Task<IReadOnlyList<TotalMensal>> TotaisPorMesAsync(string usuarioId, int ano, CancellationToken ct = default);

    Task<IReadOnlyList<TotalPorCategoria>> TotaisPorCategoriaAsync(
        string usuarioId, int ano, int mes, CancellationToken ct = default);

    Task<IReadOnlyList<TotalPorNatureza>> ReceitasPorNaturezaAsync(
        string usuarioId, int ano, int mes, CancellationToken ct = default);

    void Adicionar(Lancamento lancamento);
    void Remover(Lancamento lancamento);
}

public interface IPerfilRepository
{
    Task<PerfilMei?> ObterAsync(string usuarioId, CancellationToken ct = default);
    void Adicionar(PerfilMei perfil);
}
