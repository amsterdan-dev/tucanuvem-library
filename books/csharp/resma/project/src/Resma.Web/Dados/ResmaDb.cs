global using Microsoft.EntityFrameworkCore;
using System.Text.Json;

public record Item(int Numero, string Codigo, int Quantidade);
public record Pedido(string Comprador, string[] Mensagens, Item[] Itens,
    string? Bairro = null, bool Completo = false);

public class Ficha
{
    public required string Empresa { get; set; }
    public int Id { get; set; }
    public int Revisao { get; set; } = 1;
    public bool Aprovada { get; set; }
    public DateTimeOffset Alterada { get; set; } = DateTimeOffset.UtcNow;
    public required string Dados { get; set; }
    public Pedido Ler() => JsonSerializer.Deserialize<Pedido>(Dados)!;
    public static Ficha Nova(string empresa, int id, Pedido p) =>
        new() { Empresa = empresa, Id = id, Dados = JsonSerializer.Serialize(p) };
}

public class ResmaDb(DbContextOptions<ResmaDb> opcoes)
    : Microsoft.AspNetCore.Identity.EntityFrameworkCore.IdentityDbContext<Usuario>(opcoes)
{
    public DbSet<Ficha> Fichas => Set<Ficha>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasPostgresExtension("vector");
        b.Entity<Ativa>().HasKey(a => a.Empresa);
        b.Entity<Recibo>().HasKey(r => r.Id);
        b.Entity<Recibo>().HasIndex(r => new { r.Empresa, r.Ficha }).IsUnique();
        b.Entity<Recibo>().HasIndex(r => new { r.Empresa, r.Autor, r.Chave }).IsUnique();
        b.Entity<Recibo>().HasOne<Documento>().WithMany().HasForeignKey(r => r.Documento);
        b.Entity<Evento>().HasKey(e => e.Id);
        b.Entity<Documento>().HasKey(d => d.Id);
        b.Entity<Documento>().HasOne<Ficha>().WithMany()
            .HasForeignKey(d => new { d.Empresa, d.Ficha });
        b.Entity<Amostra>().HasKey(a => new { a.Empresa, a.Geracao, a.Codigo });
        b.Entity<Amostra>().Property(a => a.Vetor).HasColumnType("vector(1024)");
        b.Entity<Ficha>().HasKey(f => new { f.Empresa, f.Id });
        b.Entity<Ficha>().Property(f => f.Dados).HasColumnType("jsonb");
        b.Entity<Ficha>().Property(f => f.Revisao).IsConcurrencyToken();
    }
}
