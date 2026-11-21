using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using TorneosDeportivos.Application;
using TorneosDeportivos.Domain;
using TorneosDeportivos.Infrastructure;
using Xunit;

namespace TorneosDeportivos.Tests;

public class PruebasApplication
{
    private static LigaServicio CrearServicio(out AppDbContext db)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        db = new AppDbContext(opciones);
        return new LigaServicio(db, new EstrategiaTresPuntos());
    }

    private static async Task<int> InscritoAsync(LigaServicio liga, string nombre)
    {
        var equipo = await liga.CrearEquipoAsync(new EquipoInput(nombre));
        await liga.AgregarJugadorAsync(equipo.Id, new JugadorInput("Jugador A", 1));
        await liga.AgregarJugadorAsync(equipo.Id, new JugadorInput("Jugador B", 2));
        await liga.InscribirEquipoAsync(equipo.Id);
        return equipo.Id;
    }

    [Fact]
    public async Task Inscribir_Crea_La_Fila_De_Clasificacion_En_Cero()
    {
        var liga = CrearServicio(out var db);

        var id = await InscritoAsync(liga, "Halcones");

        var fila = await db.Clasificaciones.SingleAsync(c => c.EquipoId == id);
        Assert.Equal(0, fila.Pj);
        Assert.Equal(0, fila.Puntos);
    }

    [Fact]
    public async Task Programar_Rechaza_La_Pareja_Invertida_Repetida()
    {
        var liga = CrearServicio(out _);
        var a = await InscritoAsync(liga, "Halcones");
        var b = await InscritoAsync(liga, "Leones");
        await liga.ProgramarPartidoAsync(new PartidoInput(a, b, "2026-12-01", "15:00"));

        var error = await Assert.ThrowsAsync<ConflictoException>(() =>
            liga.ProgramarPartidoAsync(new PartidoInput(b, a, "2026-12-08", "15:00")));

        Assert.Equal("PARTIDO_DUPLICADO", error.Codigo);
    }

    [Fact]
    public async Task Programar_Rechaza_El_Choque_De_Agenda_Cambiando_De_Lado()
    {
        var liga = CrearServicio(out _);
        var a = await InscritoAsync(liga, "Halcones");
        var b = await InscritoAsync(liga, "Leones");
        var c = await InscritoAsync(liga, "Titanes");
        await liga.ProgramarPartidoAsync(new PartidoInput(a, b, "2026-12-01", "15:00"));

        // Halcones ahora juega de visitante, pero a la misma hora
        await Assert.ThrowsAsync<ChoqueDeAgendaException>(() =>
            liga.ProgramarPartidoAsync(new PartidoInput(c, a, "2026-12-01", "15:00")));
    }

    [Fact]
    public async Task RegistrarResultado_Actualiza_A_Ambos_Equipos()
    {
        var liga = CrearServicio(out var db);
        var a = await InscritoAsync(liga, "Halcones");
        var b = await InscritoAsync(liga, "Leones");
        var partido = await liga.ProgramarPartidoAsync(new PartidoInput(a, b, "2026-12-01", "15:00"));

        await liga.RegistrarResultadoAsync(partido.Id, new ResultadoInput(2, 1));

        var local = await db.Clasificaciones.SingleAsync(c => c.EquipoId == a);
        var visitante = await db.Clasificaciones.SingleAsync(c => c.EquipoId == b);
        Assert.Equal((1, 1, 3, 1), (local.Pj, local.Pg, local.Puntos, local.Dg));
        Assert.Equal((1, 1, 0, -1), (visitante.Pj, visitante.Pp, visitante.Puntos, visitante.Dg));
    }

    [Fact]
    public async Task Tabla_Desempata_Por_Diferencia_De_Goles()
    {
        var liga = CrearServicio(out _);
        var zorros = await InscritoAsync(liga, "Zorros");
        var aguilas = await InscritoAsync(liga, "Aguilas");
        var rival1 = await InscritoAsync(liga, "Rival Uno");
        var rival2 = await InscritoAsync(liga, "Rival Dos");

        var p1 = await liga.ProgramarPartidoAsync(new PartidoInput(zorros, rival1, "2026-12-01", "15:00"));
        var p2 = await liga.ProgramarPartidoAsync(new PartidoInput(aguilas, rival2, "2026-12-01", "15:00"));
        await liga.RegistrarResultadoAsync(p1.Id, new ResultadoInput(3, 0)); // Zorros: 3 pts, DG +3
        await liga.RegistrarResultadoAsync(p2.Id, new ResultadoInput(1, 0)); // Aguilas: 3 pts, DG +1

        var tabla = await liga.TablaAsync();

        // Empatan en puntos: por alfabeto ganaría Aguilas, pero la diferencia de goles manda
        Assert.Equal("Zorros", tabla[0].EquipoNombre);
        Assert.Equal("Aguilas", tabla[1].EquipoNombre);
    }
}

public class PruebasInfrastructure
{
    private const string Conexion =
        "Server=localhost;Database=INF5130_TF27_Pruebas;Trusted_Connection=True;TrustServerCertificate=True;";

    private static async Task<(LigaServicio Liga, AppDbContext Db)> CrearAsync()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(Conexion).Options;
        var db = new AppDbContext(opciones);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync(); // la base se reconstruye desde las migraciones
        return (new LigaServicio(db, new EstrategiaTresPuntos()), db);
    }

    private static async Task<int> InscritoAsync(LigaServicio liga, string nombre)
    {
        var equipo = await liga.CrearEquipoAsync(new EquipoInput(nombre));
        await liga.AgregarJugadorAsync(equipo.Id, new JugadorInput("Jugador A", 1));
        await liga.AgregarJugadorAsync(equipo.Id, new JugadorInput("Jugador B", 2));
        await liga.InscribirEquipoAsync(equipo.Id);
        return equipo.Id;
    }

    [Fact]
    public async Task SqlServer_Rechaza_Un_Segundo_Resultado_Para_El_Mismo_Partido()
    {
        var (liga, db) = await CrearAsync();
        var a = await InscritoAsync(liga, "Halcones");
        var b = await InscritoAsync(liga, "Leones");
        var partido = await liga.ProgramarPartidoAsync(new PartidoInput(a, b, "2026-12-01", "15:00"));
        await liga.RegistrarResultadoAsync(partido.Id, new ResultadoInput(2, 1));

        // Se intenta saltar las reglas de la aplicación y escribir directo en la base
        await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO Resultados (PartidoId, GolesLocal, GolesVisitante) VALUES ({0}, 1, 0)", partido.Id));
    }

    [Fact]
    public async Task Fallo_En_La_Clasificacion_Revierte_Tambien_El_Marcador()
    {
        var (liga, db) = await CrearAsync();
        var a = await InscritoAsync(liga, "Halcones");
        var b = await InscritoAsync(liga, "Leones");
        var partido = await liga.ProgramarPartidoAsync(new PartidoInput(a, b, "2026-12-01", "15:00"));

        // Se fuerza un fallo: la base no acepta que un equipo sume 2 o más puntos
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Clasificaciones ADD CONSTRAINT CK_Prueba CHECK (Puntos < 2)");

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            liga.RegistrarResultadoAsync(partido.Id, new ResultadoInput(2, 1)));

        db.ChangeTracker.Clear();
        Assert.Equal(0, await db.Resultados.CountAsync()); // el marcador no quedó guardado
    }
}