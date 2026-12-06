using CaixaMei.Domain;
using CaixaMei.Domain.Entidades;
using FluentAssertions;

namespace CaixaMei.UnitTests;

public class LancamentoTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 1);

    [Fact]
    public void Receita_sem_natureza_assume_prestacao_de_servicos()
    {
        var l = Lancamento.Criar("u1", TipoLancamento.Receita, "Conserto", 150m, Hoje);
        l.Natureza.Should().Be(NaturezaReceita.PrestacaoServicos);
    }

    [Fact]
    public void Despesa_nao_aceita_natureza_de_receita()
    {
        var criar = () => Lancamento.Criar("u1", TipoLancamento.Despesa, "Aluguel", 900m, Hoje,
            natureza: NaturezaReceita.RevendaMercadorias);
        criar.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10.555)]
    public void Valor_invalido_e_rejeitado(decimal valor)
    {
        var criar = () => Lancamento.Criar("u1", TipoLancamento.Despesa, "Teste", valor, Hoje);
        criar.Should().Throw<DomainException>();
    }

    [Fact]
    public void Descricao_e_aparada_e_validada()
    {
        Lancamento.Criar("u1", TipoLancamento.Despesa, "  Gasolina  ", 50m, Hoje).Descricao.Should().Be("Gasolina");
        var criar = () => Lancamento.Criar("u1", TipoLancamento.Despesa, " ", 50m, Hoje);
        criar.Should().Throw<DomainException>();
    }

    [Fact]
    public void Categoria_precisa_ser_do_mesmo_tipo()
    {
        var vendas = Categoria.Padrao(Guid.NewGuid(), "Vendas", TipoLancamento.Receita);
        var criar = () => Lancamento.Criar("u1", TipoLancamento.Despesa, "Farinha", 30m, Hoje, vendas);
        criar.Should().Throw<DomainException>().WithMessage("*não é de despesa*");
    }

    [Fact]
    public void Categoria_de_outro_usuario_e_rejeitada()
    {
        var deOutro = Categoria.Criar("u2", "Feira", TipoLancamento.Receita);
        var criar = () => Lancamento.Criar("u1", TipoLancamento.Receita, "Venda", 30m, Hoje, deOutro);
        criar.Should().Throw<DomainException>();
    }
}
