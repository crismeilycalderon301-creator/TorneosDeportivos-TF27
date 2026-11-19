namespace TorneosDeportivos.Domain;

public class Resultado
{
    public int Id { get; private set; }
    public int PartidoId { get; private set; }
    public int GolesLocal { get; private set; }
    public int GolesVisitante { get; private set; }

    private Resultado() { } // lo usa Entity Framework

    public Resultado(int golesLocal, int golesVisitante)
    {
        if (golesLocal < 0 || golesLocal > 99 || golesVisitante < 0 || golesVisitante > 99)
            throw new DominioException("Los goles de cada lado deben estar entre 0 y 99.");

        GolesLocal = golesLocal;
        GolesVisitante = golesVisitante;
    }
}