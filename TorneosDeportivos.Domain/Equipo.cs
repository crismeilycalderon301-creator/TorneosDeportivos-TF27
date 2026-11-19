namespace TorneosDeportivos.Domain;

public enum EstadoEquipo { Borrador, Inscrito }

public class Equipo
{
    public const int MinimoJugadores = 2;

    private readonly List<Jugador> _jugadores = new();

    public int Id { get; private set; }
    public string Nombre { get; private set; }
    public EstadoEquipo Estado { get; private set; } = EstadoEquipo.Borrador;
    public byte[] VersionFila { get; private set; } = Array.Empty<byte>();
    public IReadOnlyCollection<Jugador> Jugadores => _jugadores;

    private Equipo() { Nombre = string.Empty; } // lo usa Entity Framework

    public Equipo(string nombre)
    {
        Nombre = ValidarNombre(nombre);
    }

    public void CambiarNombre(string nombre)
    {
        ExigirBorrador();
        Nombre = ValidarNombre(nombre);
    }

    public Jugador AgregarJugador(string nombre, int dorsal)
    {
        ExigirBorrador();
        if (_jugadores.Any(j => j.Dorsal == dorsal))
            throw new DominioException($"El dorsal {dorsal} ya está en uso en este equipo.");

        var jugador = new Jugador(nombre, dorsal);
        _jugadores.Add(jugador);
        return jugador;
    }

    public void QuitarJugador(int dorsal)
    {
        ExigirBorrador();
        var jugador = _jugadores.FirstOrDefault(j => j.Dorsal == dorsal)
            ?? throw new DominioException($"No existe un jugador con el dorsal {dorsal}.");
        _jugadores.Remove(jugador);
    }

    public void Inscribir()
    {
        ExigirBorrador();
        if (_jugadores.Count < MinimoJugadores)
            throw new PlantillaIncompletaException(
                $"La plantilla necesita al menos {MinimoJugadores} jugadores para inscribirse.");

        Estado = EstadoEquipo.Inscrito;
    }

    private void ExigirBorrador()
    {
        if (Estado != EstadoEquipo.Borrador)
            throw new DominioException("Un equipo inscrito no puede modificar su nombre ni su plantilla.");
    }

    private static string ValidarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DominioException("El nombre del equipo es obligatorio.");
        return nombre.Trim();
    }
}