using CaixaMei.Application.Abstracoes;
using CaixaMei.Domain.Entidades;

namespace CaixaMei.Application.Perfil;

public sealed record PerfilDto(string NomeEmpresa, DateOnly DataAbertura);

public sealed class PerfilService(IPerfilRepository perfis, IUnitOfWork uow, IUsuarioAtual usuario)
{
    public async Task<PerfilDto?> ObterAsync(CancellationToken ct = default) =>
        await perfis.ObterAsync(usuario.Id, ct) is { } p ? new PerfilDto(p.NomeEmpresa, p.DataAbertura) : null;

    public async Task<PerfilDto> SalvarAsync(PerfilDto dados, CancellationToken ct = default)
    {
        var perfil = await perfis.ObterAsync(usuario.Id, ct);
        if (perfil is null)
        {
            perfil = PerfilMei.Criar(usuario.Id, dados.NomeEmpresa, dados.DataAbertura);
            perfis.Adicionar(perfil);
        }
        else
        {
            perfil.Atualizar(dados.NomeEmpresa, dados.DataAbertura);
        }

        await uow.SalvarAsync(ct);
        return new PerfilDto(perfil.NomeEmpresa, perfil.DataAbertura);
    }
}
