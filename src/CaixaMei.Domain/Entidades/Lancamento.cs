namespace CaixaMei.Domain.Entidades;

/// <summary>Uma entrada (receita) ou saída (despesa) de dinheiro.</summary>
public class Lancamento
{
    public Guid Id { get; private set; }
    public string UsuarioId { get; private set; } = "";
    public TipoLancamento Tipo { get; private set; }
    public string Descricao { get; private set; } = "";
    public decimal Valor { get; private set; }
    public DateOnly Data { get; private set; }
    public Guid? CategoriaId { get; private set; }
    public Categoria? Categoria { get; private set; }

    /// <summary>Só para receitas: entra no relatório mensal de receitas brutas.</summary>
    public NaturezaReceita? Natureza { get; private set; }

    /// <summary>Só para receitas: se houve emissão de nota fiscal.</summary>
    public bool ComNotaFiscal { get; private set; }

    public DateTime CriadoEm { get; private set; }

    private Lancamento() { }

    public static Lancamento Criar(
        string usuarioId,
        TipoLancamento tipo,
        string descricao,
        decimal valor,
        DateOnly data,
        Categoria? categoria = null,
        NaturezaReceita? natureza = null,
        bool comNotaFiscal = false)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            throw new DomainException("Usuário obrigatório.");

        var lancamento = new Lancamento
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Tipo = tipo,
            CriadoEm = DateTime.UtcNow,
        };
        lancamento.Atualizar(descricao, valor, data, categoria, natureza, comNotaFiscal);
        return lancamento;
    }

    public void Atualizar(
        string descricao,
        decimal valor,
        DateOnly data,
        Categoria? categoria,
        NaturezaReceita? natureza,
        bool comNotaFiscal)
    {
        descricao = descricao?.Trim() ?? "";
        if (descricao.Length is < 2 or > 120)
            throw new DomainException("A descrição deve ter entre 2 e 120 caracteres.");
        if (valor <= 0)
            throw new DomainException("O valor deve ser maior que zero.");
        if (decimal.Round(valor, 2) != valor)
            throw new DomainException("O valor deve ter no máximo duas casas decimais.");
        if (data.Year < 2000)
            throw new DomainException("Data inválida.");
        if (categoria is not null)
        {
            if (categoria.Tipo != Tipo)
                throw new DomainException($"A categoria \"{categoria.Nome}\" não é de {NomeTipo(Tipo)}.");
            if (!categoria.EhPadrao && categoria.UsuarioId != UsuarioId)
                throw new DomainException("Categoria não encontrada.");
        }

        if (Tipo == TipoLancamento.Receita)
        {
            Natureza = natureza ?? NaturezaReceita.PrestacaoServicos;
            ComNotaFiscal = comNotaFiscal;
        }
        else
        {
            if (natureza is not null)
                throw new DomainException("Natureza da receita só vale para receitas.");
            Natureza = null;
            ComNotaFiscal = false;
        }

        Descricao = descricao;
        Valor = valor;
        Data = data;
        Categoria = categoria;
        CategoriaId = categoria?.Id;
    }

    private static string NomeTipo(TipoLancamento tipo) =>
        tipo == TipoLancamento.Receita ? "receita" : "despesa";
}
