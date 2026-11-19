namespace TorneosDeportivos.Domain;

public readonly record struct PuntosPartido(int Local, int Visitante);

public interface IEstrategiaPuntos
{
    PuntosPartido Calcular(int golesLocal, int golesVisitante);
}

// Regla base: 3 puntos al ganador, 1 a cada equipo si empatan, 0 al perdedor.
public class EstrategiaTresPuntos : IEstrategiaPuntos
{
    public PuntosPartido Calcular(int golesLocal, int golesVisitante)
    {
        if (golesLocal > golesVisitante) return new PuntosPartido(3, 0);
        if (golesLocal < golesVisitante) return new PuntosPartido(0, 3);
        return new PuntosPartido(1, 1);
    }
}