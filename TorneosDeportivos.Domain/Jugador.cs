namespace TorneosDeportivos.Domain;

public class Jugador
{
    public int Id { get; private set; }
    public int EquipoId { get; private set; }
    public string Nombre { get; private set; }
    public int Dorsal { get; private set; }

    private Jugador() { Nombre = string.Empty; } // lo usa Entity Framework

    public Jugador(string nombre, int dorsal)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DominioException("El nombre del jugador es obligatorio.");
        if (dorsal < 1 || dorsal > 99)
            throw new DominioException("El dorsal debe estar entre 1 y 99.");

        Nombre = nombre.Trim();
        Dorsal = dorsal;
    }
    public void Actualizar(string nombre, int dorsal)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DominioException("El nombre del jugador es obligatorio.");
        if (dorsal < 1 || dorsal > 99)
            throw new DominioException("El dorsal debe estar entre 1 y 99.");

        Nombre = nombre.Trim();
        Dorsal = dorsal;
    }
}