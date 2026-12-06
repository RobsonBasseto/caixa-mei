using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;

namespace CaixaMei.IntegrationTests;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private const string Vendas = "8f1c0b52-0001-4c3e-9a10-000000000001";
    private const string Fornecedores = "8f1c0b52-0002-4c3e-9a10-000000000002";

    private async Task<HttpClient> ClienteLogadoAsync()
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@teste.com";
        var credenciais = new { email, password = "Senha12345" };

        (await client.PostAsJsonAsync("/auth/register", credenciais)).EnsureSuccessStatusCode();
        var login = await client.PostAsJsonAsync("/auth/login", credenciais);
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static Task<HttpResponseMessage> LancarAsync(HttpClient c, string tipo, string descricao, decimal valor,
        string data, string? categoriaId = null, string? natureza = null, bool nota = false) =>
        c.PostAsJsonAsync("/lancamentos", new
        {
            tipo, descricao, valor, data, categoriaId, natureza, comNotaFiscal = nota,
        });

    [Fact]
    public async Task Endpoints_exigem_autenticacao()
    {
        var anonimo = factory.CreateClient();
        (await anonimo.GetAsync("/lancamentos")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await anonimo.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Fluxo_completo_de_lancamentos_e_resumos()
    {
        var c = await ClienteLogadoAsync();
        (await c.PutAsJsonAsync("/perfil", new { nomeEmpresa = "Doces da Ana", dataAbertura = "2026-03-10" }))
            .EnsureSuccessStatusCode();

        (await LancarAsync(c, "Receita", "Bolo de aniversário", 300m, "2026-04-05", Vendas, "ProdutosIndustrializados", true))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        (await LancarAsync(c, "Receita", "Docinhos", 120.50m, "2026-04-20", Vendas, "ProdutosIndustrializados"))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        (await LancarAsync(c, "Despesa", "Farinha e açúcar", 80m, "2026-04-02", Fornecedores))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var mensal = await c.GetFromJsonAsync<JsonElement>("/resumos/mensal?ano=2026&mes=4", Json);
        mensal.GetProperty("receitas").GetDecimal().Should().Be(420.50m);
        mensal.GetProperty("despesas").GetDecimal().Should().Be(80m);
        mensal.GetProperty("saldo").GetDecimal().Should().Be(340.50m);

        var anual = await c.GetFromJsonAsync<JsonElement>("/resumos/anual?ano=2026", Json);
        anual.GetProperty("limiteMei").GetProperty("limite").GetDecimal().Should().Be(67_500m);
        anual.GetProperty("meses")[3].GetProperty("receitas").GetDecimal().Should().Be(420.50m);

        var rmrb = await c.GetFromJsonAsync<JsonElement>("/resumos/receitas-brutas?ano=2026&mes=4", Json);
        rmrb.GetProperty("industrializadosComNota").GetDecimal().Should().Be(300m);
        rmrb.GetProperty("industrializadosSemNota").GetDecimal().Should().Be(120.50m);
        rmrb.GetProperty("empresa").GetString().Should().Be("Doces da Ana");

        var csv = await c.GetStringAsync("/lancamentos/exportar.csv?ano=2026");
        csv.Should().Contain("Bolo de aniversário").And.Contain("120,50");
    }

    [Fact]
    public async Task Usuario_nao_ve_nem_altera_lancamentos_de_outro()
    {
        var ana = await ClienteLogadoAsync();
        var beto = await ClienteLogadoAsync();

        var criado = await (await LancarAsync(ana, "Receita", "Venda", 50m, "2026-05-01"))
            .Content.ReadFromJsonAsync<JsonElement>();
        var id = criado.GetProperty("id").GetString();

        (await beto.GetAsync($"/lancamentos/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await beto.DeleteAsync($"/lancamentos/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var lista = await beto.GetFromJsonAsync<JsonElement>("/lancamentos?ano=2026");
        lista.GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task Regras_de_negocio_viram_400_com_mensagem()
    {
        var c = await ClienteLogadoAsync();

        var categoriaErrada = await LancarAsync(c, "Despesa", "Farinha", 10m, "2026-05-01", Vendas);
        categoriaErrada.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await categoriaErrada.Content.ReadAsStringAsync()).Should().Contain("não é de despesa");

        (await LancarAsync(c, "Despesa", "", -5m, "2026-05-01"))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Categoria_em_uso_nao_pode_ser_excluida()
    {
        var c = await ClienteLogadoAsync();
        var categoria = await (await c.PostAsJsonAsync("/categorias", new { nome = "Feira", tipo = "Receita" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var id = categoria.GetProperty("id").GetString();

        await LancarAsync(c, "Receita", "Feira de sábado", 200m, "2026-05-02", id);

        (await c.DeleteAsync($"/categorias/{id}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await c.DeleteAsync($"/categorias/{Vendas}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
