using CaixaMei.Application.Abstracoes;
using CaixaMei.Domain.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CaixaMei.Infrastructure.Persistencia;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<IdentityUser>(options), IUnitOfWork
{
    public DbSet<Lancamento> Lancamentos => Set<Lancamento>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<PerfilMei> Perfis => Set<PerfilMei>();

    public Task SalvarAsync(CancellationToken ct = default) => SaveChangesAsync(ct);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Categoria>(e =>
        {
            e.ToTable("categorias");
            e.HasKey(c => c.Id);
            e.Property(c => c.Nome).HasMaxLength(60).IsRequired();
            e.Property(c => c.UsuarioId).HasMaxLength(450);
            e.Property(c => c.Tipo).HasConversion<string>().HasMaxLength(10);
            e.HasIndex(c => c.UsuarioId);
            e.Ignore(c => c.EhPadrao);
            e.HasData(CategoriasPadrao.Todas);
        });

        builder.Entity<Lancamento>(e =>
        {
            e.ToTable("lancamentos");
            e.HasKey(l => l.Id);
            e.Property(l => l.UsuarioId).HasMaxLength(450).IsRequired();
            e.Property(l => l.Descricao).HasMaxLength(120).IsRequired();
            e.Property(l => l.Valor).HasPrecision(12, 2);
            e.Property(l => l.Tipo).HasConversion<string>().HasMaxLength(10);
            e.Property(l => l.Natureza).HasConversion<string>().HasMaxLength(30);
            e.HasOne(l => l.Categoria).WithMany().HasForeignKey(l => l.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<IdentityUser>().WithMany().HasForeignKey(l => l.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(l => new { l.UsuarioId, l.Data });
        });

        builder.Entity<PerfilMei>(e =>
        {
            e.ToTable("perfis_mei");
            e.HasKey(p => p.UsuarioId);
            e.Property(p => p.NomeEmpresa).HasMaxLength(100).IsRequired();
            e.HasOne<IdentityUser>().WithOne().HasForeignKey<PerfilMei>(p => p.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
