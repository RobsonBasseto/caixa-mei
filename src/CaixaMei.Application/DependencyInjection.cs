using CaixaMei.Application.Categorias;
using CaixaMei.Application.Lancamentos;
using CaixaMei.Application.Perfil;
using CaixaMei.Application.Resumos;
using CaixaMei.Domain.Regras;
using Microsoft.Extensions.DependencyInjection;

namespace CaixaMei.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, decimal tetoAnualMei)
    {
        services.AddSingleton(new LimiteMei(tetoAnualMei));
        services.AddScoped<LancamentoService>();
        services.AddScoped<CategoriaService>();
        services.AddScoped<PerfilService>();
        services.AddScoped<ResumoService>();
        return services;
    }
}
