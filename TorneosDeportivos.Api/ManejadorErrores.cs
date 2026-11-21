using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Application;
using TorneosDeportivos.Domain;

namespace TorneosDeportivos.Api;

public class CredencialesInvalidasException : AppException
{
    public CredencialesInvalidasException()
        : base(401, "CREDENCIALES_INVALIDAS", "El correo o la contraseña no son válidos.") { }
}

public class ManejadorErrores : IExceptionHandler
{
    private readonly IProblemDetailsService _problemas;

    public ManejadorErrores(IProblemDetailsService problemas) => _problemas = problemas;

    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception ex, CancellationToken ct)
    {
        var (estado, codigo, titulo) = ex switch
        {
            AppException a => (a.Estado, a.Codigo, TituloDe(a.Estado)),
            PlantillaIncompletaException => (409, "PLANTILLA_INCOMPLETA", "Plantilla incompleta"),
            ChoqueDeAgendaException => (409, "CHOQUE_AGENDA", "Choque de agenda"),
            ResultadoYaRegistradoException => (409, "RESULTADO_EXISTENTE", "Resultado ya registrado"),
            DominioException => (400, "VALIDACION", "Solicitud inválida"),
            DbUpdateException => (409, "CONFLICTO", "Conflicto al guardar"),
            _ => (500, "ERROR_INTERNO", "Error interno")
        };

        var detalle = estado == 500 ? "Ocurrió un error inesperado."
            : ex is DbUpdateException ? "La operación entra en conflicto con datos ya existentes."
            : ex.Message;

        var problema = new ProblemDetails { Status = estado, Title = titulo, Detail = detalle };
        problema.Extensions["code"] = codigo;

        contexto.Response.StatusCode = estado;
        return await _problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = problema,
            Exception = ex
        });
    }

    private static string TituloDe(int estado) => estado switch
    {
        400 => "Solicitud inválida",
        401 => "No autorizado",
        404 => "No encontrado",
        409 => "Conflicto",
        _ => "Error"
    };
}