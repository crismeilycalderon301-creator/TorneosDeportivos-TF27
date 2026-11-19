namespace TorneosDeportivos.Domain;

public class DominioException : Exception
{
    public DominioException(string mensaje) : base(mensaje) { }
}

public class PlantillaIncompletaException : DominioException
{
    public PlantillaIncompletaException(string mensaje) : base(mensaje) { }
}

public class ChoqueDeAgendaException : DominioException
{
    public ChoqueDeAgendaException(string mensaje) : base(mensaje) { }
}

public class ResultadoYaRegistradoException : DominioException
{
    public ResultadoYaRegistradoException(string mensaje) : base(mensaje) { }
}