namespace TorneosDeportivos.Application;

public record EquipoDto(int Id, string Nombre, string Estado);
public record EquipoInput(string Nombre);
public record JugadorDto(int Id, int EquipoId, string Nombre, int Dorsal);
public record JugadorInput(string Nombre, int Dorsal);
public record ResultadoDto(int Id, int GolesLocal, int GolesVisitante);
public record PartidoDto(int Id, int LocalId, int VisitanteId, string Fecha, string Hora, string Estado, ResultadoDto? Resultado);
public record PartidoInput(int LocalId, int VisitanteId, string Fecha, string Hora);
public record ResultadoInput(int GolesLocal, int GolesVisitante);
public record FilaTabla(int Posicion, int EquipoId, string EquipoNombre, int Pj, int Pg, int Pe, int Pp, int Gf, int Gc, int Dg, int Puntos);
public record Resumen(int EquiposInscritos, int EquiposBorrador, int PartidosProgramados, int PartidosFinalizados);