using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using TorneosDeportivos.Domain;

namespace TorneosDeportivos.Application;

public class LigaServicio
{
    private readonly IAppDbContext _db;
    private readonly IEstrategiaPuntos _puntos;

    public LigaServicio(IAppDbContext db, IEstrategiaPuntos puntos)
    {
        _db = db;
        _puntos = puntos;
    }

    // ---------- Resumen ----------
    public async Task<Resumen> ResumenAsync(CancellationToken ct = default)
    {
        var inscritos = await _db.Equipos.CountAsync(e => e.Estado == EstadoEquipo.Inscrito, ct);
        var borrador = await _db.Equipos.CountAsync(e => e.Estado == EstadoEquipo.Borrador, ct);
        var programados = await _db.Partidos.CountAsync(p => p.Resultado == null, ct);
        var finalizados = await _db.Partidos.CountAsync(p => p.Resultado != null, ct);
        return new Resumen(inscritos, borrador, programados, finalizados);
    }

    // ---------- Equipos ----------
    public async Task<List<EquipoDto>> ListarEquiposAsync(CancellationToken ct = default)
    {
        var equipos = await _db.Equipos.OrderBy(e => e.Nombre).ToListAsync(ct);
        return equipos.Select(AEquipoDto).ToList();
    }

    public async Task<EquipoDto> ObtenerEquipoAsync(int id, CancellationToken ct = default)
        => AEquipoDto(await BuscarEquipoAsync(id, false, ct));

    public async Task<EquipoDto> CrearEquipoAsync(EquipoInput input, CancellationToken ct = default)
    {
        var equipo = new Equipo(input.Nombre);
        await ValidarNombreUnicoAsync(equipo.Nombre, null, ct);
        _db.Equipos.Add(equipo);
        await _db.SaveChangesAsync(ct);
        return AEquipoDto(equipo);
    }

    public async Task<EquipoDto> ActualizarEquipoAsync(int id, EquipoInput input, CancellationToken ct = default)
    {
        var equipo = await BuscarEquipoAsync(id, false, ct);
        ExigirBorrador(equipo);
        var nombre = (input.Nombre ?? string.Empty).Trim();
        await ValidarNombreUnicoAsync(nombre, id, ct);
        equipo.CambiarNombre(nombre);
        await _db.SaveChangesAsync(ct);
        return AEquipoDto(equipo);
    }

    public async Task EliminarEquipoAsync(int id, CancellationToken ct = default)
    {
        var equipo = await BuscarEquipoAsync(id, true, ct);
        ExigirBorrador(equipo);
        _db.Equipos.Remove(equipo);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<EquipoDto> InscribirEquipoAsync(int id, CancellationToken ct = default)
    {
        var equipo = await BuscarEquipoAsync(id, true, ct);
        if (equipo.Estado == EstadoEquipo.Inscrito) return AEquipoDto(equipo);

        equipo.Inscribir(); // lanza PlantillaIncompletaException si faltan jugadores
        if (!await _db.Clasificaciones.AnyAsync(c => c.EquipoId == id, ct))
            _db.Clasificaciones.Add(new Clasificacion(id)); // clasificación en cero

        await _db.SaveChangesAsync(ct);
        return AEquipoDto(equipo);
    }

    // ---------- Jugadores ----------
    public async Task<List<JugadorDto>> ListarJugadoresAsync(int equipoId, CancellationToken ct = default)
    {
        var equipo = await BuscarEquipoAsync(equipoId, true, ct);
        return equipo.Jugadores.OrderBy(j => j.Dorsal).Select(AJugadorDto).ToList();
    }

    public async Task<JugadorDto> ObtenerJugadorAsync(int equipoId, int jugadorId, CancellationToken ct = default)
    {
        var equipo = await BuscarEquipoAsync(equipoId, true, ct);
        return AJugadorDto(BuscarJugador(equipo, jugadorId));
    }

    public async Task<JugadorDto> AgregarJugadorAsync(int equipoId, JugadorInput input, CancellationToken ct = default)
    {
        var equipo = await BuscarEquipoAsync(equipoId, true, ct);
        ExigirBorrador(equipo);
        if (equipo.Jugadores.Any(j => j.Dorsal == input.Dorsal))
            throw new ConflictoException("DORSAL_DUPLICADO", $"El dorsal {input.Dorsal} ya está en uso en este equipo.");

        var jugador = equipo.AgregarJugador(input.Nombre, input.Dorsal);
        await _db.SaveChangesAsync(ct);
        return AJugadorDto(jugador);
    }

    public async Task<JugadorDto> ActualizarJugadorAsync(int equipoId, int jugadorId, JugadorInput input, CancellationToken ct = default)
    {
        var equipo = await BuscarEquipoAsync(equipoId, true, ct);
        ExigirBorrador(equipo);
        var jugador = BuscarJugador(equipo, jugadorId);
        if (equipo.Jugadores.Any(j => j.Id != jugadorId && j.Dorsal == input.Dorsal))
            throw new ConflictoException("DORSAL_DUPLICADO", $"El dorsal {input.Dorsal} ya está en uso en este equipo.");

        jugador.Actualizar(input.Nombre, input.Dorsal);
        await _db.SaveChangesAsync(ct);
        return AJugadorDto(jugador);
    }

    public async Task EliminarJugadorAsync(int equipoId, int jugadorId, CancellationToken ct = default)
    {
        var equipo = await BuscarEquipoAsync(equipoId, true, ct);
        ExigirBorrador(equipo);
        var jugador = BuscarJugador(equipo, jugadorId);
        equipo.QuitarJugador(jugador.Dorsal);
        await _db.SaveChangesAsync(ct);
    }

    // ---------- Partidos ----------
    public async Task<List<PartidoDto>> ListarPartidosAsync(CancellationToken ct = default)
    {
        var partidos = await _db.Partidos.Include(p => p.Resultado)
            .OrderBy(p => p.Fecha).ThenBy(p => p.Hora).ToListAsync(ct);
        return partidos.Select(APartidoDto).ToList();
    }

    public async Task<PartidoDto> ProgramarPartidoAsync(PartidoInput input, CancellationToken ct = default)
    {
        if (!DateOnly.TryParseExact(input.Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            throw new ValidacionException("La fecha es inválida. Use el formato yyyy-MM-dd.");
        if (!TimeOnly.TryParseExact(input.Hora, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var hora))
            throw new ValidacionException("La hora es inválida. Use el formato HH:mm.");

        // El Domain rechaza equipos iguales
        var partido = new Partido(input.LocalId, input.VisitanteId, fecha, hora);

        var local = await BuscarEquipoAsync(input.LocalId, false, ct);
        var visitante = await BuscarEquipoAsync(input.VisitanteId, false, ct);
        if (local.Estado != EstadoEquipo.Inscrito || visitante.Estado != EstadoEquipo.Inscrito)
            throw new ConflictoException("EQUIPO_SIN_INSCRIBIR", "Ambos equipos deben estar inscritos para programar un partido.");

        var a = input.LocalId;
        var b = input.VisitanteId;

        // Pareja repetida, en cualquier orden
        if (await _db.Partidos.AnyAsync(p =>
                (p.LocalId == a && p.VisitanteId == b) || (p.LocalId == b && p.VisitanteId == a), ct))
            throw new ConflictoException("PARTIDO_DUPLICADO", "Estos dos equipos ya tienen un partido programado entre sí.");

        // Choque de agenda: alguno de los dos ya juega a esa fecha y hora
        var horaPartido = partido.Hora;
        if (await _db.Partidos.AnyAsync(p => p.Fecha == fecha && p.Hora == horaPartido &&
                (p.LocalId == a || p.VisitanteId == a || p.LocalId == b || p.VisitanteId == b), ct))
            throw new ChoqueDeAgendaException("Uno de los equipos ya tiene un partido en esa fecha y hora.");

        _db.Partidos.Add(partido);
        await _db.SaveChangesAsync(ct);
        return APartidoDto(partido);
    }

    public async Task<PartidoDto> RegistrarResultadoAsync(int partidoId, ResultadoInput input, CancellationToken ct = default)
    {
        var partido = await _db.Partidos.Include(p => p.Resultado)
            .FirstOrDefaultAsync(p => p.Id == partidoId, ct)
            ?? throw new NoEncontradoException("Partido no encontrado.");

        partido.RegistrarResultado(input.GolesLocal, input.GolesVisitante); // una sola vez

        var puntos = _puntos.Calcular(input.GolesLocal, input.GolesVisitante);
        var filaLocal = await ClasificacionDeAsync(partido.LocalId, ct);
        var filaVisitante = await ClasificacionDeAsync(partido.VisitanteId, ct);

        filaLocal.RegistrarPartido(input.GolesLocal, input.GolesVisitante, puntos.Local);
        filaVisitante.RegistrarPartido(input.GolesVisitante, input.GolesLocal, puntos.Visitante);

        // Un solo SaveChanges: el marcador y ambas clasificaciones se guardan juntos o no se guarda nada
        await _db.SaveChangesAsync(ct);
        return APartidoDto(partido);
    }

    // ---------- Tabla de posiciones ----------
    public async Task<List<FilaTabla>> TablaAsync(CancellationToken ct = default)
    {
        var filas = await _db.Clasificaciones
            .Join(_db.Equipos, c => c.EquipoId, e => e.Id, (c, e) => new { Fila = c, Nombre = e.Nombre })
            .ToListAsync(ct);

        var ordenadas = filas
            .OrderByDescending(x => x.Fila.Puntos)
            .ThenByDescending(x => x.Fila.Dg)
            .ThenByDescending(x => x.Fila.Gf)
            .ThenBy(x => x.Nombre, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.Fila.EquipoId)
            .ToList();

        return ordenadas.Select((x, i) => new FilaTabla(
            i + 1, x.Fila.EquipoId, x.Nombre,
            x.Fila.Pj, x.Fila.Pg, x.Fila.Pe, x.Fila.Pp,
            x.Fila.Gf, x.Fila.Gc, x.Fila.Dg, x.Fila.Puntos)).ToList();
    }

    // ---------- Ayudas ----------
    private async Task<Equipo> BuscarEquipoAsync(int id, bool conJugadores, CancellationToken ct)
    {
        IQueryable<Equipo> consulta = _db.Equipos;
        if (conJugadores) consulta = consulta.Include(e => e.Jugadores);
        return await consulta.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NoEncontradoException("Equipo no encontrado.");
    }

    private static Jugador BuscarJugador(Equipo equipo, int jugadorId)
        => equipo.Jugadores.FirstOrDefault(j => j.Id == jugadorId)
           ?? throw new NoEncontradoException("Jugador no encontrado en este equipo.");

    private static void ExigirBorrador(Equipo equipo)
    {
        if (equipo.Estado == EstadoEquipo.Inscrito)
            throw new ConflictoException("PLANTILLA_CERRADA", "Un equipo inscrito no se puede modificar.");
    }

    private async Task ValidarNombreUnicoAsync(string nombre, int? idActual, CancellationToken ct)
    {
        if (await _db.Equipos.AnyAsync(e => e.Nombre == nombre && e.Id != idActual, ct))
            throw new ConflictoException("NOMBRE_DUPLICADO", "Ya existe un equipo con ese nombre.");
    }

    private async Task<Clasificacion> ClasificacionDeAsync(int equipoId, CancellationToken ct)
    {
        var fila = await _db.Clasificaciones.FirstOrDefaultAsync(c => c.EquipoId == equipoId, ct);
        if (fila is null)
        {
            fila = new Clasificacion(equipoId);
            _db.Clasificaciones.Add(fila);
        }
        return fila;
    }

    private static EquipoDto AEquipoDto(Equipo e) => new(e.Id, e.Nombre, e.Estado.ToString());

    private static JugadorDto AJugadorDto(Jugador j) => new(j.Id, j.EquipoId, j.Nombre, j.Dorsal);

    private static PartidoDto APartidoDto(Partido p) => new(
        p.Id, p.LocalId, p.VisitanteId,
        p.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        p.Hora.ToString("HH:mm", CultureInfo.InvariantCulture),
        p.Estado.ToString(),
        p.Resultado is null ? null : new ResultadoDto(p.Resultado.Id, p.Resultado.GolesLocal, p.Resultado.GolesVisitante));
}