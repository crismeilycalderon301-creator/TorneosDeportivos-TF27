using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Domain;
using TorneosDeportivos.Application;

namespace TorneosDeportivos.Infrastructure;

public class AppDbContext : IdentityDbContext<IdentityUser>, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Equipo> Equipos => Set<Equipo>();
    public DbSet<Jugador> Jugadores => Set<Jugador>();
    public DbSet<Partido> Partidos => Set<Partido>();
    public DbSet<Resultado> Resultados => Set<Resultado>();
    public DbSet<Clasificacion> Clasificaciones => Set<Clasificacion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Equipo>(e =>
        {
            e.ToTable("Equipos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(100).IsRequired()
                .UseCollation("Latin1_General_100_CI_AS");
            e.HasIndex(x => x.Nombre).IsUnique();
            e.Property(x => x.Estado).HasConversion<string>().HasMaxLength(12).IsRequired();
            e.Property(x => x.VersionFila).IsRowVersion();
            e.HasMany(x => x.Jugadores).WithOne().HasForeignKey(j => j.EquipoId);
            e.Navigation(x => x.Jugadores).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Jugador>(e =>
        {
            e.ToTable("Jugadores");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            e.Property(x => x.Dorsal).HasColumnType("tinyint");
            e.HasIndex(x => new { x.EquipoId, x.Dorsal }).IsUnique();
        });

        modelBuilder.Entity<Partido>(e =>
        {
            e.ToTable("Partidos");
            e.HasKey(x => x.Id);
            e.Ignore(x => x.Estado);
            e.Property(x => x.Fecha).HasColumnType("date");
            e.Property(x => x.Hora).HasColumnType("time(0)");
            e.Property(x => x.VersionFila).IsRowVersion();

            // Columnas calculadas: la pareja ordenada de equipos
            e.Property<int>("EquipoMenorId").HasComputedColumnSql(
                "CASE WHEN [LocalId] < [VisitanteId] THEN [LocalId] ELSE [VisitanteId] END", stored: true);
            e.Property<int>("EquipoMayorId").HasComputedColumnSql(
                "CASE WHEN [LocalId] > [VisitanteId] THEN [LocalId] ELSE [VisitanteId] END", stored: true);

            e.HasIndex("EquipoMenorId", "EquipoMayorId").IsUnique(); // pareja única
            e.HasIndex(x => new { x.LocalId, x.Fecha, x.Hora });
            e.HasIndex(x => new { x.VisitanteId, x.Fecha, x.Hora });

            e.HasOne<Equipo>().WithMany().HasForeignKey(x => x.LocalId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Equipo>().WithMany().HasForeignKey(x => x.VisitanteId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Resultado).WithOne().HasForeignKey<Resultado>(r => r.PartidoId);

            e.ToTable(t => t.HasCheckConstraint("CK_Partidos_EquiposDistintos", "[LocalId] <> [VisitanteId]"));
        });

        modelBuilder.Entity<Resultado>(e =>
        {
            e.ToTable("Resultados");
            e.HasKey(x => x.Id);
            e.Property(x => x.GolesLocal).HasColumnType("tinyint");
            e.Property(x => x.GolesVisitante).HasColumnType("tinyint");
            e.HasIndex(x => x.PartidoId).IsUnique(); // un solo resultado por partido
        });

        modelBuilder.Entity<Clasificacion>(e =>
        {
            e.ToTable("Clasificaciones");
            e.HasKey(x => x.EquipoId);
            e.Property(x => x.EquipoId).ValueGeneratedNever();
            e.Ignore(x => x.Dg);
            e.Property<int>("DgColumna").HasColumnName("Dg")
                .HasComputedColumnSql("[Gf] - [Gc]", stored: true);
            e.Property(x => x.VersionFila).IsRowVersion();
            e.HasOne<Equipo>().WithOne().HasForeignKey<Clasificacion>(c => c.EquipoId);
        });
    }
}