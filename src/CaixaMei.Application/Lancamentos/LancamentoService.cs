using CaixaMei.Application.Abstracoes;
using CaixaMei.Domain.Entidades;

namespace CaixaMei.Application.Lancamentos;

public sealed record LancamentoDto(
    Guid Id,
    TipoLancamento Tipo,
    string Descricao,
    decimal Valor,
    DateOnly Data,
    Guid? CategoriaId,
    string? Categoria,
    NaturezaReceita? Natureza,
    bool ComNotaFiscal)
{
    public static LancamentoDto De(Lancamento l) => new(
        l.Id, l.Tipo, l.Descricao, l.Valor, l.Data, l.CategoriaId, l.Categoria?.Nome, l.Natureza, l.ComNotaFiscal);
}

public sealed record SalvarLancamento(
    TipoLancamento Tipo,
    string Descricao,
    decimal Valor,
    DateOnly Data,
    Guid? CategoriaId,
    NaturezaReceita? Natureza,
    bool ComNotaFiscal);

public sealed record Pagina<T>(IReadOnlyList<T> Itens, int Total, int NumeroPagina, int TamanhoPagina);

public sealed class LancamentoService(
    ILancamentoRepository lancamentos,
    ICategoriaRepository categorias,
    IUnitOfWork uow,
    IUsuarioAtual usuario)
{
    public const int TamanhoMaximoPagina = 200;

    public async Task<Pagina<LancamentoDto>> ListarAsync(FiltroLancamentos filtro, CancellationToken ct = default)
    {
        filtro = filtro with
        {
            Pagina = Math.Max(1, filtro.Pagina),
            TamanhoPagina = Math.Clamp(filtro.TamanhoPagina, 1, TamanhoMaximoPagina),
        };
        var (itens, total) = await lancamentos.ListarAsync(usuario.Id, filtro, ct);
        return new Pagina<LancamentoDto>(
            itens.Select(LancamentoDto.De).ToList(), total, filtro.Pagina, filtro.TamanhoPagina);
    }

    public async Task<LancamentoDto> ObterAsync(Guid id, CancellationToken ct = default) =>
        LancamentoDto.De(await ObterEntidadeAsync(id, ct));

    public async Task<LancamentoDto> CriarAsync(SalvarLancamento dados, CancellationToken ct = default)
    {
        var categoria = await ObterCategoriaAsync(dados.CategoriaId, ct);
        var lancamento = Lancamento.Criar(
            usuario.Id, dados.Tipo, dados.Descricao, dados.Valor, dados.Data,
            categoria, dados.Natureza, dados.ComNotaFiscal);
        lancamentos.Adicionar(lancamento);
        await uow.SalvarAsync(ct);
        return LancamentoDto.De(lancamento);
    }

    public async Task<LancamentoDto> AtualizarAsync(Guid id, SalvarLancamento dados, CancellationToken ct = default)
    {
        var lancamento = await ObterEntidadeAsync(id, ct);
        if (lancamento.Tipo != dados.Tipo)
            throw new Domain.DomainException("Não é possível trocar o tipo do lançamento. Exclua e crie outro.");
        var categoria = await ObterCategoriaAsync(dados.CategoriaId, ct);
        lancamento.Atualizar(dados.Descricao, dados.Valor, dados.Data, categoria, dados.Natureza, dados.ComNotaFiscal);
        await uow.SalvarAsync(ct);
        return LancamentoDto.De(lancamento);
    }

    public async Task RemoverAsync(Guid id, CancellationToken ct = default)
    {
        lancamentos.Remover(await ObterEntidadeAsync(id, ct));
        await uow.SalvarAsync(ct);
    }

    private async Task<Lancamento> ObterEntidadeAsync(Guid id, CancellationToken ct) =>
        await lancamentos.ObterAsync(id, usuario.Id, ct)
        ?? throw new NaoEncontradoException("Lançamento não encontrado.");

    private async Task<Categoria?> ObterCategoriaAsync(Guid? id, CancellationToken ct)
    {
        if (id is null)
            return null;
        return await categorias.ObterAsync(id.Value, usuario.Id, ct)
               ?? throw new NaoEncontradoException("Categoria não encontrada.");
    }
}
