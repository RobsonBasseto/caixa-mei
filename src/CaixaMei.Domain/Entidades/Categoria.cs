namespace CaixaMei.Domain.Entidades;

/// <summary>
/// Categoria de lançamento. Categorias sem <see cref="UsuarioId"/> são padrão do sistema
/// e aparecem para todos; as demais pertencem a um usuário.
/// </summary>
public class Categoria
{
    public Guid Id { get; private set; }
    public string? UsuarioId { get; private set; }
    public string Nome { get; private set; } = "";
    public TipoLancamento Tipo { get; private set; }

    public bool EhPadrao => UsuarioId is null;

    private Categoria() { }

    public static Categoria Criar(string usuarioId, string nome, TipoLancamento tipo)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            throw new DomainException("Usuário obrigatório.");
        var categoria = new Categoria { Id = Guid.NewGuid(), UsuarioId = usuarioId, Tipo = tipo };
        categoria.Renomear(nome);
        return categoria;
    }

    /// <summary>Usado só no seed das categorias padrão.</summary>
    public static Categoria Padrao(Guid id, string nome, TipoLancamento tipo) =>
        new() { Id = id, Nome = nome, Tipo = tipo };

    public void Renomear(string nome)
    {
        nome = nome?.Trim() ?? "";
        if (nome.Length is < 2 or > 60)
            throw new DomainException("O nome da categoria deve ter entre 2 e 60 caracteres.");
        Nome = nome;
    }
}
