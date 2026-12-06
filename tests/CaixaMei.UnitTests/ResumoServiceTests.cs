using CaixaMei.Application.Abstracoes;
using CaixaMei.Application.Resumos;
using CaixaMei.Domain.Entidades;
using CaixaMei.Domain.Regras;
using FluentAssertions;

namespace CaixaMei.UnitTests;

public class ResumoServiceTests
{
    private sealed class Usuario : IUsuarioAtual { public string Id => "u1"; }
    private sealed class Relogio(DateOnly hoje) : IRelogio { public DateOnly Hoje => hoje; }

    private sealed class Perfis(PerfilMei? perfil) : IPerfilRepository
    {
        public Task<PerfilMei?> ObterAsync(string usuarioId, CancellationToken ct = default) => Task.FromResult(perfil);
        public void Adicionar(PerfilMei p) { }
    }

    private sealed class Lancamentos(List<TotalMensal> mensais, List<TotalPorNatureza>? naturezas = null)
        : ILancamentoRepository
    {
        public Task<IReadOnlyList<TotalMensal>> TotaisPorMesAsync(string u, int ano, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TotalMensal>>(mensais);

        public Task<IReadOnlyList<TotalPorNatureza>> ReceitasPorNaturezaAsync(string u, int a, int m, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TotalPorNatureza>>(naturezas ?? []);

        public Task<IReadOnlyList<TotalPorCategoria>> TotaisPorCategoriaAsync(string u, int a, int m, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TotalPorCategoria>>([]);

        public Task<(IReadOnlyList<Lancamento> Itens, int Total)> ListarAsync(string u, FiltroLancamentos f, CancellationToken ct = default) =>
            throw new NotImplementedException();
        public Task<Lancamento?> ObterAsync(Guid id, string u, CancellationToken ct = default) => throw new NotImplementedException();
        public void Adicionar(Lancamento l) { }
        public void Remover(Lancamento l) { }
    }

    private static ResumoService Criar(Lancamentos lancamentos, PerfilMei? perfil = null, DateOnly? hoje = null) =>
        new(lancamentos, new Perfis(perfil), new Usuario(), new Relogio(hoje ?? new DateOnly(2026, 6, 15)),
            new LimiteMei(81_000m));

    [Fact]
    public async Task Anual_soma_meses_e_avisa_quando_o_ritmo_estoura_o_limite()
    {
        // 8.000/mês até junho: 48.000 acumulado (59%), mas projeção de 96.000
        var totais = Enumerable.Range(1, 6)
            .Select(m => new TotalMensal(m, TipoLancamento.Receita, 8_000m))
            .Append(new TotalMensal(2, TipoLancamento.Despesa, 1_500m))
            .ToList();

        var resumo = await Criar(new Lancamentos(totais)).AnualAsync(2026);

        resumo.Receitas.Should().Be(48_000m);
        resumo.Despesas.Should().Be(1_500m);
        resumo.Meses.Should().HaveCount(12);
        resumo.Meses[1].Saldo.Should().Be(6_500m);
        resumo.LimiteMei.Situacao.Should().Be(SituacaoLimite.Tranquilo);
        resumo.LimiteMei.Projecao.Should().Be(96_000m);
        resumo.LimiteMei.Mensagem.Should().Contain("ritmo atual");
    }

    [Fact]
    public async Task Anual_usa_limite_proporcional_no_ano_de_abertura()
    {
        var perfil = PerfilMei.Criar("u1", "Doces da Ana", new DateOnly(2026, 7, 1));
        var resumo = await Criar(new Lancamentos([]), perfil, new DateOnly(2026, 8, 1)).AnualAsync(2026);

        resumo.LimiteMei.Limite.Should().Be(40_500m); // 6 meses × 6.750
    }

    [Fact]
    public async Task Relatorio_de_receitas_brutas_separa_natureza_e_nota()
    {
        var naturezas = new List<TotalPorNatureza>
        {
            new(NaturezaReceita.RevendaMercadorias, true, 1_000m),
            new(NaturezaReceita.RevendaMercadorias, false, 250m),
            new(NaturezaReceita.PrestacaoServicos, false, 400m),
        };

        var r = await Criar(new Lancamentos([], naturezas)).ReceitasBrutasAsync(2026, 5);

        r.RevendaComNota.Should().Be(1_000m);
        r.RevendaSemNota.Should().Be(250m);
        r.TotalRevenda.Should().Be(1_250m);
        r.ServicosSemNota.Should().Be(400m);
        r.TotalGeral.Should().Be(1_650m);
    }

    [Fact]
    public async Task Projecao_ignora_o_mes_corrente_incompleto()
    {
        var totais = Enumerable.Range(1, 11).Select(m => new TotalMensal(m, TipoLancamento.Receita, 6_000m))
            .Append(new TotalMensal(12, TipoLancamento.Receita, 500m)).ToList();

        var resumo = await Criar(new Lancamentos(totais), hoje: new DateOnly(2026, 12, 6)).AnualAsync(2026);

        resumo.LimiteMei.Faturamento.Should().Be(66_500m);
        resumo.LimiteMei.Projecao.Should().Be(72_000m);
    }

    [Fact]
    public async Task Mes_invalido_e_rejeitado()
    {
        var acao = () => Criar(new Lancamentos([])).MensalAsync(2026, 13);
        await acao.Should().ThrowAsync<CaixaMei.Domain.DomainException>();
    }
}

public class ProjecaoNoMesCorrenteTests
{
    [Fact]
    public void Mes_corrente_pela_metade_nao_derruba_a_projecao()
    {
        // Mesma lógica do ResumoService: média dos meses fechados (jan-nov) × 12.
        var receitas = Enumerable.Repeat(6_000m, 11).Append(500m).ToList();
        CaixaMei.Domain.Regras.LimiteMei.Projecao(receitas, mesAtual: 11).Should().Be(72_000m);
    }
}
