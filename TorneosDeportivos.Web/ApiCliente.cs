using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TorneosDeportivos.Web;

public record EquipoVm(int Id, string Nombre, string Estado);
public record JugadorVm(int Id, int EquipoId, string Nombre, int Dorsal);
public record ResultadoVm(int Id, int GolesLocal, int GolesVisitante);
public record PartidoVm(int Id, int LocalId, int VisitanteId, string Fecha, string Hora, string Estado, ResultadoVm? Resultado);
public record FilaVm(int Posicion, int EquipoId, string EquipoNombre, int Pj, int Pg, int Pe, int Pp, int Gf, int Gc, int Dg, int Puntos);
public record ResumenVm(int EquiposInscritos, int EquiposBorrador, int PartidosProgramados, int PartidosFinalizados);
public record SesionVm(string AccessToken, string Nombre, string[] Roles);
public record Respuesta<T>(T? Datos, string? Error);

public class ApiCliente
{
    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _contexto;

    public ApiCliente(HttpClient http, IHttpContextAccessor contexto)
    {
        _http = http;
        _contexto = contexto;
    }

    private void PonerToken()
    {
        var token = _contexto.HttpContext?.User.FindFirst("access_token")?.Value;
        _http.DefaultRequestHeaders.Authorization =
            token is null ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<Respuesta<SesionVm>> LoginAsync(string email, string contrasena)
    {
        try
        {
            var r = await _http.PostAsJsonAsync("api/auth/login", new { email, contrasena });
            if (!r.IsSuccessStatusCode) return new(null, await LeerErrorAsync(r));
            return new(await r.Content.ReadFromJsonAsync<SesionVm>(), null);
        }
        catch (HttpRequestException)
        {
            return new(null, "No se pudo conectar con la API. ¿Está encendida?");
        }
    }

    public async Task<Respuesta<T>> GetAsync<T>(string url)
    {
        PonerToken();
        try
        {
            var r = await _http.GetAsync(url);
            if (!r.IsSuccessStatusCode) return new(default, await LeerErrorAsync(r));
            return new(await r.Content.ReadFromJsonAsync<T>(), null);
        }
        catch (HttpRequestException)
        {
            return new(default, "No se pudo conectar con la API. ¿Está encendida?");
        }
    }

    // Devuelve null si todo salió bien, o el mensaje de error de la API
    public async Task<string?> EnviarAsync(HttpMethod metodo, string url, object? cuerpo = null)
    {
        PonerToken();
        try
        {
            var peticion = new HttpRequestMessage(metodo, url);
            if (cuerpo is not null) peticion.Content = JsonContent.Create(cuerpo);
            var r = await _http.SendAsync(peticion);
            return r.IsSuccessStatusCode ? null : await LeerErrorAsync(r);
        }
        catch (HttpRequestException)
        {
            return "No se pudo conectar con la API. ¿Está encendida?";
        }
    }

    private static async Task<string> LeerErrorAsync(HttpResponseMessage r)
    {
        if (r.StatusCode == HttpStatusCode.Forbidden) return "No tienes permiso para esta acción.";
        if (r.StatusCode == HttpStatusCode.Unauthorized && r.RequestMessage?.RequestUri?.AbsolutePath.EndsWith("login") != true)
            return "Tu sesión expiró. Cierra sesión y vuelve a entrar.";
        try
        {
            using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
            var raiz = doc.RootElement;
            if (raiz.TryGetProperty("detail", out var detalle) && detalle.GetString() is { Length: > 0 } texto)
                return texto;
            if (raiz.TryGetProperty("errors", out _))
                return "Datos inválidos. Revisa el formulario.";
            if (raiz.TryGetProperty("title", out var titulo) && titulo.GetString() is { Length: > 0 } t)
                return t;
        }
        catch { }
        return $"Error {(int)r.StatusCode}.";
    }
}