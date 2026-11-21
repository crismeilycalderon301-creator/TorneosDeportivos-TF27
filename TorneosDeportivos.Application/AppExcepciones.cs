namespace TorneosDeportivos.Application;

public abstract class AppException : Exception
{
    public int Estado { get; }
    public string Codigo { get; }

    protected AppException(int estado, string codigo, string mensaje) : base(mensaje)
    {
        Estado = estado;
        Codigo = codigo;
    }
}

public class NoEncontradoException : AppException
{
    public NoEncontradoException(string mensaje) : base(404, "NO_ENCONTRADO", mensaje) { }
}

public class ConflictoException : AppException
{
    public ConflictoException(string codigo, string mensaje) : base(409, codigo, mensaje) { }
}

public class ValidacionException : AppException
{
    public ValidacionException(string mensaje) : base(400, "VALIDACION", mensaje) { }
}