using CaixaMei.Domain.Regras;
using FluentAssertions;

namespace CaixaMei.UnitTests;

public class LimiteMeiTests
{
    private readonly LimiteMei _limite = new(81_000m);

    [Fact]
    public void Ano_cheio_usa_o_teto_inteiro()
    {
        _limite.LimiteDoAno(2026, new DateOnly(2024, 5, 1)).Should().Be(81_000m);
        _limite.LimiteDoAno(2026, null).Should().Be(81_000m);
    }

    [Theory]
    [InlineData(1, 81_000)]
    [InlineData(3, 67_500)] // março a dezembro = 10 meses × 6.750
    [InlineData(12, 6_750)]
    public void Ano_de_abertura_e_proporcional_aos_meses_ativos(int mesAbertura, decimal esperado)
    {
        _limite.LimiteDoAno(2026, new DateOnly(2026, mesAbertura, 15)).Should().Be(esperado);
    }

    [Fact]
    public void Ano_anterior_a_abertura_tem_limite_zero()
    {
        _limite.LimiteDoAno(2025, new DateOnly(2026, 1, 1)).Should().Be(0);
    }

    [Theory]
    [InlineData(0, SituacaoLimite.Tranquilo)]
    [InlineData(64_799.99, SituacaoLimite.Tranquilo)]
    [InlineData(64_800, SituacaoLimite.Atencao)] // 80%
    [InlineData(81_000, SituacaoLimite.Atencao)] // exatamente no limite ainda não excedeu
    [InlineData(81_000.01, SituacaoLimite.ExcedidoDentroDaTolerancia)]
    [InlineData(97_200, SituacaoLimite.ExcedidoDentroDaTolerancia)] // +20%
    [InlineData(97_200.01, SituacaoLimite.ExcedidoForaDaTolerancia)]
    public void Situacao_segue_as_faixas_da_lei(decimal faturamento, SituacaoLimite esperada)
    {
        LimiteMei.Situacao(faturamento, 81_000m).Should().Be(esperada);
    }

    [Fact]
    public void Projecao_usa_a_media_dos_meses_decorridos()
    {
        var receitas = new decimal[12];
        receitas[0] = 5_000; receitas[1] = 7_000; receitas[2] = 6_000;

        // média 6.000 nos 3 primeiros meses → 72.000 no ano
        LimiteMei.Projecao(receitas, mesAtual: 3).Should().Be(72_000m);
    }

    [Fact]
    public void Projecao_no_ano_de_abertura_conta_so_os_meses_ativos()
    {
        var receitas = new decimal[12];
        receitas[9] = 4_000; receitas[10] = 6_000; // abriu em outubro

        // média 5.000 em out-nov → 3 meses ativos (out a dez) = 15.000
        LimiteMei.Projecao(receitas, mesAtual: 11, primeiroMesAtivo: 10).Should().Be(15_000m);
    }

    [Fact]
    public void Teto_precisa_ser_positivo()
    {
        var criar = () => new LimiteMei(0);
        criar.Should().Throw<ArgumentOutOfRangeException>();
    }
}
