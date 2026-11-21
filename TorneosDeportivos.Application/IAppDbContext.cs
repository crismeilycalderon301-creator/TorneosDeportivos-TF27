using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Domain;


namespace TorneosDeportivos.Application;

public interface IAppDbContext
{
    DbSet<Equipo> Equipos { get; }
    DbSet<Jugador> Jugadores { get; }
    DbSet<Partido> Partidos { get; }
    DbSet<Resultado> Resultados { get; }
    DbSet<Clasificacion> Clasificaciones { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
