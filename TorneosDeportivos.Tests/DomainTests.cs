using TorneosDeportivos.Domain;
using Xunit;

namespace TorneosDeportivos.Tests;

public class DomainTests
{
    [Fact]
    public void Inscribir_Rechaza_Plantilla_Incompleta()
    {
        var equipo = new Equipo("Halcones");
        equipo.AgregarJugador("Ana", 1); // solo un jugador

        Assert.Throws<PlantillaIncompletaException>(() => equipo.Inscribir());
    }

    [Fact]
    public void AgregarJugador_Rechaza_Dorsal_Duplicado()
    {
        var equipo = new Equipo("Halcones");
        equipo.AgregarJugador("Ana", 7);

        Assert.Throws<DominioException>(() => equipo.AgregarJugador("Luisa", 7));
    }

    [Fact]
    public void Partido_Rechaza_Equipos_Iguales()
    {
        Assert.Throws<DominioException>(() =>
            new Partido(1, 1, new DateOnly(2026, 11, 25), new TimeOnly(18, 0)));
    }

    [Fact]
    public void Estrategia_Calcula_Puntos_De_Victoria_Y_Empate()
    {
        var estrategia = new EstrategiaTresPuntos();

        Assert.Equal(new PuntosPartido(3, 0), estrategia.Calcular(2, 1)); // gana local
        Assert.Equal(new PuntosPartido(0, 3), estrategia.Calcular(0, 1)); // gana visitante
        Assert.Equal(new PuntosPartido(1, 1), estrategia.Calcular(0, 0)); // empate
    }

    [Fact]
    public void RegistrarResultado_Rechaza_Segundo_Resultado()
    {
        var partido = new Partido(1, 2, new DateOnly(2026, 11, 25), new TimeOnly(18, 0));
        partido.RegistrarResultado(2, 1);

        Assert.Throws<ResultadoYaRegistradoException>(() => partido.RegistrarResultado(3, 0));
    }
}