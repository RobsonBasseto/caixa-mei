using CaixaMei.Application.Abstracoes;
using CaixaMei.Domain;
using CaixaMei.Domain.Entidades;

namespace CaixaMei.Application.Categorias;

public sealed record CategoriaDto(Guid Id, string Nome, TipoLancamento Tipo, bool Padrao)
{
    public static CategoriaDto De(Categoria c) => new(c.Id, c.Nome, c.Tipo, c.EhPadrao);
}

public sealed record SalvarCategoria(string Nome, TipoLancamento Tipo);

public sealed class CategoriaService(
    ICategoriaRepository categorias,
    IUnitOfWork uow,
    IUsuarioAtual usuario)
{
    public async Task<IReadOnlyList<CategoriaDto>> ListarAsync(CancellationToken ct = default) =>
        (await categorias.ListarAsync(usuario.Id, ct))
            .OrderBy(c => c.Tipo).ThenBy(c => c.Nome)
            .Select(CategoriaDto.De)
            .ToList();

    public async Task<CategoriaDto> CriarAsync(SalvarCategoria dados, CancellationToken ct = default)
    {
        await GarantirNomeUnicoAsync(dados.Nome, dados.Tipo, null, ct);
        var categoria = Categoria.Criar(usuario.Id, dados.Nome, dados.Tipo);
        categorias.Adicionar(categoria);
        await uow.SalvarAsync(ct);
        return CategoriaDto.De(categoria);
    }

    public async Task<CategoriaDto> RenomearAsync(Guid id, string nome, CancellationToken ct = default)
    {
        var categoria = await ObterDoUsuarioAsync(id, ct);
        await GarantirNomeUnicoAsync(nome, categoria.Tipo, id, ct);
        categoria.Renomear(nome);
        await uow.SalvarAsync(ct);
        return CategoriaDto.De(categoria);
    }

    public async Task RemoverAsync(Guid id, CancellationToken ct = default)
    {
        var categoria = await ObterDoUsuarioAsync(id, ct);
        if (await categorias.EmUsoAsync(id, ct))
            throw new DomainException("Essa categoria tem lançamentos. Mova os lançamentos antes de excluir.");
        categorias.Remover(categoria);
        await uow.SalvarAsync(ct);
    }

    private async Task<Categoria> ObterDoUsuarioAsync(Guid id, CancellationToken ct)
    {
        var categoria = await categorias.ObterAsync(id, usuario.Id, ct)
            ?? throw new NaoEncontradoException("Categoria não encontrada.");
        if (categoria.EhPadrao)
            throw new DomainException("Categorias padrão não podem ser alteradas.");
        return categoria;
    }

    private async Task GarantirNomeUnicoAsync(string nome, TipoLancamento tipo, Guid? ignorar, CancellationToken ct)
    {
        var existentes = await categorias.ListarAsync(usuario.Id, ct);
        var nomeNormalizado = nome?.Trim() ?? "";
        if (existentes.Any(c => c.Id != ignorar && c.Tipo == tipo &&
                                string.Equals(c.Nome, nomeNormalizado, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"Já existe uma categoria \"{nomeNormalizado}\".");
    }
}
