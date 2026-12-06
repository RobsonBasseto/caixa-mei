using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace CaixaMei.IntegrationTests;

/// <summary>
/// Sobe a API em memória contra um banco PostgreSQL de teste criado só para esta execução.
/// Conexão base em CAIXAMEI_TEST_POSTGRES (padrão: o Postgres do docker-compose).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _banco = $"caixamei_teste_{Guid.NewGuid():N}";

    private static string ConexaoBase =>
        Environment.GetEnvironmentVariable("CAIXAMEI_TEST_POSTGRES")
        ?? "Host=localhost;Port=5432;Username=caixamei;Password=caixamei;Database=postgres";

    private string ConexaoTeste => new NpgsqlConnectionStringBuilder(ConexaoBase) { Database = _banco }.ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Postgres", ConexaoTeste);
        builder.UseSetting("Banco:AplicarMigrations", "true");
    }

    public Task InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var conexao = new NpgsqlConnection(ConexaoBase);
        await conexao.OpenAsync();
        await using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_banco}\" WITH (FORCE)", conexao);
        await cmd.ExecuteNonQueryAsync();
    }
}
