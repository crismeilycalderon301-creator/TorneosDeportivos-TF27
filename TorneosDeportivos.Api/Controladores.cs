using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TorneosDeportivos.Application;

namespace TorneosDeportivos.Api;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Gestor = "Gestor";
}

public record LoginInput(string Email, string Contrasena);
public record Sesion(string AccessToken, string Nombre, string[] Roles);

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _usuarios;
    private readonly IConfiguration _config;

    public AuthController(UserManager<IdentityUser> usuarios, IConfiguration config)
    {
        _usuarios = usuarios;
        _config = config;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<Sesion>> Login(LoginInput input)
    {
        var usuario = await _usuarios.FindByEmailAsync(input.Email);
        if (usuario is null || !await _usuarios.CheckPasswordAsync(usuario, input.Contrasena))
            throw new CredencialesInvalidasException();

        var roles = (await _usuarios.GetRolesAsync(usuario)).ToArray();
        var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            Expires = DateTime.UtcNow.AddHours(8),
            SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = usuario.Id,
                ["name"] = usuario.Email!,
                ["role"] = roles
            }
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return Ok(new Sesion(token, usuario.Email!, roles));
    }
}

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly LigaServicio _liga;
    public DashboardController(LigaServicio liga) => _liga = liga;

    [HttpGet]
    public async Task<ActionResult<Resumen>> Get(CancellationToken ct) => Ok(await _liga.ResumenAsync(ct));
}

[ApiController]
[Route("api/equipos")]
[Authorize]
public class EquiposController : ControllerBase
{
    private readonly LigaServicio _liga;
    public EquiposController(LigaServicio liga) => _liga = liga;

    [HttpGet]
    public async Task<ActionResult<List<EquipoDto>>> Listar(CancellationToken ct)
        => Ok(await _liga.ListarEquiposAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EquipoDto>> Obtener(int id, CancellationToken ct)
        => Ok(await _liga.ObtenerEquipoAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<EquipoDto>> Crear(EquipoInput input, CancellationToken ct)
    {
        var equipo = await _liga.CrearEquipoAsync(input, ct);
        return Created($"/api/equipos/{equipo.Id}", equipo);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<EquipoDto>> Actualizar(int id, EquipoInput input, CancellationToken ct)
        => Ok(await _liga.ActualizarEquipoAsync(id, input, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        await _liga.EliminarEquipoAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/inscripcion")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<EquipoDto>> Inscribir(int id, CancellationToken ct)
        => Ok(await _liga.InscribirEquipoAsync(id, ct));

    [HttpGet("{id:int}/jugadores")]
    public async Task<ActionResult<List<JugadorDto>>> ListarJugadores(int id, CancellationToken ct)
        => Ok(await _liga.ListarJugadoresAsync(id, ct));

    [HttpGet("{id:int}/jugadores/{jugadorId:int}")]
    public async Task<ActionResult<JugadorDto>> ObtenerJugador(int id, int jugadorId, CancellationToken ct)
        => Ok(await _liga.ObtenerJugadorAsync(id, jugadorId, ct));

    [HttpPost("{id:int}/jugadores")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<JugadorDto>> AgregarJugador(int id, JugadorInput input, CancellationToken ct)
    {
        var jugador = await _liga.AgregarJugadorAsync(id, input, ct);
        return Created($"/api/equipos/{id}/jugadores/{jugador.Id}", jugador);
    }

    [HttpPut("{id:int}/jugadores/{jugadorId:int}")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<JugadorDto>> ActualizarJugador(int id, int jugadorId, JugadorInput input, CancellationToken ct)
        => Ok(await _liga.ActualizarJugadorAsync(id, jugadorId, input, ct));

    [HttpDelete("{id:int}/jugadores/{jugadorId:int}")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> EliminarJugador(int id, int jugadorId, CancellationToken ct)
    {
        await _liga.EliminarJugadorAsync(id, jugadorId, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/partidos")]
[Authorize]
public class PartidosController : ControllerBase
{
    private readonly LigaServicio _liga;
    public PartidosController(LigaServicio liga) => _liga = liga;

    [HttpGet]
    public async Task<ActionResult<List<PartidoDto>>> Listar(CancellationToken ct)
        => Ok(await _liga.ListarPartidosAsync(ct));

    [HttpPost]
    public async Task<ActionResult<PartidoDto>> Programar(PartidoInput input, CancellationToken ct)
    {
        var partido = await _liga.ProgramarPartidoAsync(input, ct);
        return Created($"/api/partidos/{partido.Id}", partido);
    }

    [HttpPost("{id:int}/resultado")]
    public async Task<ActionResult<PartidoDto>> RegistrarResultado(int id, ResultadoInput input, CancellationToken ct)
        => Ok(await _liga.RegistrarResultadoAsync(id, input, ct));
}

[ApiController]
[Route("api/clasificacion")]
[Authorize]
public class ClasificacionController : ControllerBase
{
    private readonly LigaServicio _liga;
    public ClasificacionController(LigaServicio liga) => _liga = liga;

    [HttpGet]
    public async Task<ActionResult<List<FilaTabla>>> Get(CancellationToken ct)
        => Ok(await _liga.TablaAsync(ct));
}