using Microsoft.EntityFrameworkCore;
using MonitorImpressoras.Api.Dominio;

namespace MonitorImpressoras.Api.Dados;

public class MonitorDbContext(DbContextOptions<MonitorDbContext> options) : DbContext(options)
{
    public DbSet<Impressora> Impressoras => Set<Impressora>();
    public DbSet<Leitura> Leituras => Set<Leitura>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Impressora>(e =>
        {
            e.Property(i => i.Id).ValueGeneratedNever();
            e.Property(i => i.Nome).HasMaxLength(100);
            e.Property(i => i.Modelo).HasMaxLength(100);
            e.HasIndex(i => i.Nome).IsUnique();
        });

        modelBuilder.Entity<Leitura>(e =>
        {
            e.Property(l => l.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(l => l.Arquivo).HasMaxLength(260);
            e.HasOne<Impressora>().WithMany().HasForeignKey(l => l.ImpressoraId);

            // Atende "últimas leituras da impressora X" sem ordenar a tabela inteira.
            e.HasIndex(l => new { l.ImpressoraId, l.ColetadaEm, l.Id }).IsDescending(false, true, true);
        });
    }
}
