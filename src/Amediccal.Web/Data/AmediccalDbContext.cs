using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Data;

public sealed class AmediccalDbContext : DbContext
{
    public AmediccalDbContext(DbContextOptions<AmediccalDbContext> options)
        : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Bitacora> Bitacoras => Set<Bitacora>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<HistoriaClinica> HistoriasClinicas => Set<HistoriaClinica>();
    public DbSet<Atencion> Atenciones => Set<Atencion>();
    public DbSet<ConstantesVitales> SignosVitales => Set<ConstantesVitales>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Rol>(rol =>
        {
            rol.Property(r => r.IdRol).ValueGeneratedNever();
            rol.HasIndex(r => r.Nombre).IsUnique();
        });

        modelBuilder.Entity<Usuario>(usuario =>
        {
            usuario.HasIndex(u => u.NombreUsuario).IsUnique();
            usuario.HasIndex(u => u.Correo).IsUnique();

            // Evita que dos intentos simultáneos pisen el contador de fallos.
            usuario.Property(u => u.IntentosFallidos).IsConcurrencyToken();

            usuario.Property(u => u.CreadoEn)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSDATETIME()");
            usuario.Property(u => u.BloqueadoHasta).HasColumnType("datetime2(0)");
            usuario.Property(u => u.UltimoAcceso).HasColumnType("datetime2(0)");

            usuario.HasOne(u => u.Rol)
                .WithMany(r => r.Usuarios)
                .HasForeignKey(u => u.IdRol)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // hc.Atencion tiene triggers en SQL Server; EF no puede usar OUTPUT en esa tabla.
        modelBuilder.Entity<Atencion>()
            .ToTable("Atencion", "hc", t => t.UseSqlOutputClause(false));
    }
}