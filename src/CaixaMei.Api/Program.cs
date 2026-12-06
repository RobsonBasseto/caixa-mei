using CaixaMei.Api.Endpoints;
using CaixaMei.Api.Infra;
using CaixaMei.Application;
using CaixaMei.Application.Abstracoes;
using CaixaMei.Infrastructure;
using CaixaMei.Infrastructure.Persistencia;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Postgres.");
var tetoMei = builder.Configuration.GetValue("Mei:TetoAnual", 81_000m);

builder.Services.AddApplication(tetoMei);
builder.Services.AddInfrastructure(connectionString);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtualHttp>();

builder.Services.AddAuthorization();
builder.Services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme);
builder.Services.AddIdentityCore<IdentityUser>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 8;
        o.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddApiEndpoints();

// Chaves que assinam os tokens: em container, aponte para um volume para os logins sobreviverem a restarts.
if (builder.Configuration["DataProtection:Diretorio"] is { Length: > 0 } dirChaves)
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(dirChaves));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorDeErros>();
builder.Services.AddValidation();
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<DocumentoOpenApi>());
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

var origensPermitidas = builder.Configuration.GetSection("Cors:Origens").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origensPermitidas).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (app.Configuration.GetValue("Banco:AplicarMigrations", app.Environment.IsDevelopment()))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapScalarApiReference("/docs", o => o.WithTitle("Caixa MEI API"));
app.MapGet("/", () => Results.Redirect("/docs")).ExcludeFromDescription();
app.MapHealthChecks("/health");

app.MapGroup("/auth").WithTags("Autenticação").MapIdentityApi<IdentityUser>();
app.MapPerfil();
app.MapCategorias();
app.MapLancamentos();
app.MapResumos();

app.Run();

/// <summary>Exposto para os testes de integração (WebApplicationFactory).</summary>
public partial class Program;
