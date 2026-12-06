using CaixaMei.Application.Abstracoes;
using CaixaMei.Domain.Entidades;
using CaixaMei.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace CaixaMei.Infrastructure.Repositorios;

public sealed class CategoriaRepository(AppDbContext db) : ICategoriaRepository
{
    public async Task<IReadOnlyList<Categoria>> ListarAsync(string usuarioId, CancellationToken ct = default) =>
        await db.Categorias.Where(c => c.UsuarioId == null || c.UsuarioId == usuarioId).ToListAsync(ct);

    public Task<Categoria?> ObterAsync(Guid id, string usuarioId, CancellationToken ct = default) =>
        db.Categorias.FirstOrDefaultAsync(c => c.Id == id && (c.UsuarioId == null || c.UsuarioId == usuarioId), ct);

    public Task<bool> EmUsoAsync(Guid id, CancellationToken ct = default) =>
        db.Lancamentos.AnyAsync(l => l.CategoriaId == id, ct);

    public void Adicionar(Categoria categoria) => db.Categorias.Add(categoria);
    public void Remover(Categoria categoria) => db.Categorias.Remove(categoria);
}

public sealed class LancamentoRepository(AppDbContext db) : ILancamentoRepository
{
    public async Task<(IReadOnlyList<Lancamento> Itens, int Total)> ListarAsync(
        string usuarioId, FiltroLancamentos filtro, CancellationToken ct = default)
    {
        var query = db.Lancamentos.AsNoTracking().Include(l => l.Categoria)
            .Where(l => l.UsuarioId == usuarioId);

        if (filtro.Ano is { } ano)
        {
            var (inicio, fim) = Periodo(ano, filtro.Mes);
            query = query.Where(l => l.Data >= inicio && l.Data <= fim);
        }
        if (filtro.Tipo is { } tipo)
            query = query.Where(l => l.Tipo == tipo);
        if (filtro.CategoriaId is { } categoriaId)
            query = query.Where(l => l.CategoriaId == categoriaId);
        if (!string.IsNullOrWhiteSpace(filtro.Busca))
            query = query.Where(l => EF.Functions.ILike(l.Descricao, $"%{filtro.Busca.Trim()}%"));

        var total = await query.CountAsync(ct);
        var itens = await query
            .OrderByDescending(l => l.Data).ThenByDescending(l => l.CriadoEm)
            .Skip((filtro.Pagina - 1) * filtro.TamanhoPagina)
            .Take(filtro.TamanhoPagina)
            .ToListAsync(ct);
        return (itens, total);
    }

    public Task<Lancamento?> ObterAsync(Guid id, string usuarioId, CancellationToken ct = default) =>
        db.Lancamentos.Include(l => l.Categoria).FirstOrDefaultAsync(l => l.Id == id && l.UsuarioId == usuarioId, ct);

    public async Task<IReadOnlyList<TotalMensal>> TotaisPorMesAsync(string usuarioId, int ano, CancellationToken ct = default)
    {
        var (inicio, fim) = Periodo(ano, null);
        return await db.Lancamentos
            .Where(l => l.UsuarioId == usuarioId && l.Data >= inicio && l.Data <= fim)
            .GroupBy(l => new { l.Data.Month, l.Tipo })
            .Select(g => new TotalMensal(g.Key.Month, g.Key.Tipo, g.Sum(l => l.Valor)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TotalPorCategoria>> TotaisPorCategoriaAsync(
        string usuarioId, int ano, int mes, CancellationToken ct = default)
    {
        var (inicio, fim) = Periodo(ano, mes);
        return await db.Lancamentos
            .Where(l => l.UsuarioId == usuarioId && l.Data >= inicio && l.Data <= fim)
            .GroupBy(l => new { l.CategoriaId, Nome = l.Categoria != null ? l.Categoria.Nome : null, l.Tipo })
            .Select(g => new TotalPorCategoria(g.Key.CategoriaId, g.Key.Nome, g.Key.Tipo, g.Sum(l => l.Valor)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TotalPorNatureza>> ReceitasPorNaturezaAsync(
        string usuarioId, int ano, int mes, CancellationToken ct = default)
    {
        var (inicio, fim) = Periodo(ano, mes);
        return await db.Lancamentos
            .Where(l => l.UsuarioId == usuarioId && l.Tipo == TipoLancamento.Receita &&
                        l.Data >= inicio && l.Data <= fim && l.Natureza != null)
            .GroupBy(l => new { l.Natureza, l.ComNotaFiscal })
            .Select(g => new TotalPorNatureza(g.Key.Natureza!.Value, g.Key.ComNotaFiscal, g.Sum(l => l.Valor)))
            .ToListAsync(ct);
    }

    public void Adicionar(Lancamento lancamento) => db.Lancamentos.Add(lancamento);
    public void Remover(Lancamento lancamento) => db.Lancamentos.Remove(lancamento);

    private static (DateOnly Inicio, DateOnly Fim) Periodo(int ano, int? mes) => mes is { } m
        ? (new DateOnly(ano, m, 1), new DateOnly(ano, m, 1).AddMonths(1).AddDays(-1))
        : (new DateOnly(ano, 1, 1), new DateOnly(ano, 12, 31));
}

public sealed class PerfilRepository(AppDbContext db) : IPerfilRepository
{
    public Task<PerfilMei?> ObterAsync(string usuarioId, CancellationToken ct = default) =>
        db.Perfis.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId, ct);

    public void Adicionar(PerfilMei perfil) => db.Perfis.Add(perfil);
}
