namespace CaixaMei.Domain.Entidades;

/// <summary>Dados do MEI usados no cálculo do limite anual.</summary>
public class PerfilMei
{
    public string UsuarioId { get; private set; } = "";
    public string NomeEmpresa { get; private set; } = "";
    public DateOnly DataAbertura { get; private set; }

    private PerfilMei() { }

    public static PerfilMei Criar(string usuarioId, string nomeEmpresa, DateOnly dataAbertura)
    {
        var perfil = new PerfilMei { UsuarioId = usuarioId };
        perfil.Atualizar(nomeEmpresa, dataAbertura);
        return perfil;
    }

    public void Atualizar(string nomeEmpresa, DateOnly dataAbertura)
    {
        nomeEmpresa = nomeEmpresa?.Trim() ?? "";
        if (nomeEmpresa.Length is < 2 or > 100)
            throw new DomainException("O nome da empresa deve ter entre 2 e 100 caracteres.");
        if (dataAbertura.Year < 2009)
            throw new DomainException("O MEI existe desde 2009. Confira a data de abertura.");
        NomeEmpresa = nomeEmpresa;
        DataAbertura = dataAbertura;
    }
}
