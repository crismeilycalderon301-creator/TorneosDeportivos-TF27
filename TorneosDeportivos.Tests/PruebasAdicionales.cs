using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Application;
using TorneosDeportivos.Domain;
using TorneosDeportivos.Infrastructure;
using Xunit;

namespace TorneosDeportivos.Tests;

public class PruebasDomain
{
    [Fact]
    public void Inscribir_Con_Plantilla_Completa_Cambia_El_Estado()
    {
        var equipo = new Equipo("Halcones");
        equipo.AgregarJugador("Ana", 1);
        equipo.AgregarJugador("Luisa", 2);

        equipo.Inscribir();

        Assert.Equal(EstadoEquipo.Inscrito, equipo.Estado);
    }

    [Fact]
    public void Equipo_Inscrito_Rechaza_Cambios_En_La_Plantilla()
    {
        var equipo = new Equipo("Halcones");
        equipo.AgregarJugador("Ana", 1);
        equipo.AgregarJugador("Luisa", 2);
        equipo.Inscribir();

        Assert.Throws<DominioException>(() => equipo.AgregarJugador("Marta", 3));
    }

    [Fact]
    public void Clasificacion_Acumula_Los_Datos_Del_Partido()
    {
        var fila = new Clasificacion(1);

        fila.RegistrarPartido(golesAFavor: 2, golesEnContra: 1, puntos: 3);

        Assert.Equal(1, fila.Pj);
        Assert.Equal(1, fila.Pg);
        Assert.Equal(3, fila.Puntos);
        Assert.Equal(1, fila.Dg);
    }
}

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

    private static async Task<int> EquipoInscritoAsync(LigaServicio liga, string nombre, int dorsalA, int dorsalB)
    {
        var equipo = await liga.CrearEquipoAsync(new EquipoInput(nombre));
        await liga.AgregarJugadorAsync(equipo.Id, new JugadorInput("Jugador A", dorsalA));
        await liga.AgregarJugadorAsync(equipo.Id, new JugadorInput("Jugador B", dorsalB));
        await liga.InscribirEquipoAsync(equipo.Id);
        return equipo.Id;
    }

    [Fact]
    public async Task Inscribir_Crea_La_Clasificacion_En_Cero()
    {
        var liga = CrearServicio(out var db);

        var id = await EquipoInscritoAsync(liga, "Halcones", 1, 2);

        var fila = await db.Clasificaciones.SingleAsync(c => c.EquipoId == id);
        Assert.Equal(0, fila.Pj);
        Assert.Equal(0, fila.Puntos);
    }

    [Fact]
    public async Task Programar_Rechaza_Una_Pareja_Repetida()
    {
        var liga = CrearServicio(out _);
        var a = await EquipoInscritoAsync(liga, "Halcones", 1, 2);
        var b = await EquipoInscritoAsync(liga, "Leones", 1, 2);
        await liga.ProgramarPartidoAsync(new PartidoInput(a, b, "2026-12-01", "15:00"));

        var error = await Assert.ThrowsAsync<ConflictoException>(() =>
            liga.ProgramarPartidoAsync(new PartidoInput(b, a, "2026-12-08", "15:00")));

        Assert.Equal("PARTIDO_DUPLICADO", error.Codigo);
    }

    [Fact]
    public async Task Programar_Rechaza_El_Choque_De_Agenda()
    {
        var liga = CrearServicio(out _);
        var a = await EquipoInscritoAsync(liga, "Halcones", 1, 2);
        var b = await EquipoInscritoAsync(liga, "Leones", 1, 2);
        var c = await EquipoInscritoAsync(liga, "Titanes", 1, 2);
        await liga.ProgramarPartidoAsync(new PartidoInput(a, b, "2026-12-01", "15:00"));

        await Assert.ThrowsAsync<ChoqueDeAgendaException>(() =>
            liga.ProgramarPartidoAsync(new PartidoInput(a, c, "2026-12-01", "15:00")));
    }

    [Fact]
    public async Task RegistrarResultado_Actualiza_La_Tabla_De_Posiciones()
    {
        var liga = CrearServicio(out _);
        var a = await EquipoInscritoAsync(liga, "Halcones", 1, 2);
        var b = await EquipoInscritoAsync(liga, "Leones", 1, 2);
        var partido = await liga.ProgramarPartidoAsync(new PartidoInput(a, b, "2026-12-01", "15:00"));

        await liga.RegistrarResultadoAsync(partido.Id, new ResultadoInput(2, 1));
        var tabla = await liga.TablaAsync();

        Assert.Equal("Halcones", tabla[0].EquipoNombre);
        Assert.Equal(3, tabla[0].Puntos);
        Assert.Equal(0, tabla[1].Puntos);
        Assert.Equal(1, tabla[0].Pj);
    }
}