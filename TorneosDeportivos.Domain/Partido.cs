namespace TorneosDeportivos.Domain;

public enum EstadoPartido { Programado, Finalizado }

public class Partido
{
    public int Id { get; private set; }
    public int LocalId { get; private set; }
    public int VisitanteId { get; private set; }
    public DateOnly Fecha { get; private set; }
    public TimeOnly Hora { get; private set; }
    public Resultado? Resultado { get; private set; }
    public byte[] VersionFila { get; private set; } = Array.Empty<byte>();

    // El estado se deriva del resultado: sin marcador es Programado, con marcador es Finalizado.
    public EstadoPartido Estado =>
        Resultado is null ? EstadoPartido.Programado : EstadoPartido.Finalizado;

    private Partido() { } // lo usa Entity Framework

    public Partido(int localId, int visitanteId, DateOnly fecha, TimeOnly hora)
    {
        if (localId == visitanteId)
            throw new DominioException("Un equipo no puede jugar contra sí mismo.");

        LocalId = localId;
        VisitanteId = visitanteId;
        Fecha = fecha;
        Hora = new TimeOnly(hora.Hour, hora.Minute); // precisión de minutos
    }

    public Resultado RegistrarResultado(int golesLocal, int golesVisitante)
    {
        if (Resultado is not null)
            throw new ResultadoYaRegistradoException("Este partido ya tiene un resultado registrado.");

        Resultado = new Resultado(golesLocal, golesVisitante);
        return Resultado;
    }
}