using Microsoft.EntityFrameworkCore;
using Usuarios.Domain.Entities;

namespace Usuarios.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {

    }
    // Registrar entidades
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<PreferenciasUsuario> PreferenciasUsuarios { get; set; }
    public DbSet<PreferenciasCategoria> PreferenciasCategorias { get; set; }
    public DbSet<RestriccionesUsuario> RestriccionesUsuarios { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(u => u.Id);

            entity.HasIndex(u => u.GoogleId)
                .IsUnique();
        });

        modelBuilder.Entity<PreferenciasUsuario>()
            .HasIndex(p => p.UsuarioId)
            .IsUnique();

        modelBuilder.Entity<RestriccionesUsuario>()
            .HasIndex(r => r.UsuarioId)
            .IsUnique();

        modelBuilder.Entity<PreferenciasCategoria>()
            .HasIndex(pc => new { pc.PreferenciasUsuarioId, pc.CategoriaCodigo })
            .IsUnique();


        // configuracicón de refresh token
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(rt => rt.Id);

            entity.HasIndex(rt => rt.TokenHash)
                .IsUnique();

            entity.HasOne(rt => rt.Usuario)
                .WithMany()
                .HasForeignKey(rt => rt.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(rt => rt.TokenHash)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(rt => rt.ReplacedByTokenHash)
                .HasMaxLength(64);
        });

        // Carga de datos de prueba
        modelBuilder.Seed();
    }
}
