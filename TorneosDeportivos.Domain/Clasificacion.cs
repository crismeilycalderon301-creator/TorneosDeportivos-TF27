namespace TorneosDeportivos.Domain;

public class Clasificacion
{
    public int EquipoId { get; private set; }
    public int Pj { get; private set; }
    public int Pg { get; private set; }
    public int Pe { get; private set; }
    public int Pp { get; private set; }
    public int Gf { get; private set; }
    public int Gc { get; private set; }
    public int Dg => Gf - Gc;
    public int Puntos { get; private set; }
    public byte[] VersionFila { get; private set; } = Array.Empty<byte>();

    private Clasificacion() { } // lo usa Entity Framework

    public Clasificacion(int equipoId)
    {
        EquipoId = equipoId;
    }

    public void RegistrarPartido(int golesAFavor, int golesEnContra, int puntos)
    {
        Pj++;
        if (golesAFavor > golesEnContra) Pg++;
        else if (golesAFavor == golesEnContra) Pe++;
        else Pp++;

        Gf += golesAFavor;
        Gc += golesEnContra;
        Puntos += puntos;
    }
}