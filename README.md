# TF27 · Liga de Torneos Deportivos

Proyecto de INF-5130. Aplicación para inscribir equipos con su plantilla, programar partidos, registrar resultados y ver la tabla de posiciones.

## Tecnologías
.NET 10, C#, ASP.NET Core (API REST con JWT e Identity), Razor Pages, Entity Framework Core, SQL Server y xUnit.

## Estructura
- `TorneosDeportivos.Domain`: entidades, reglas de negocio, excepciones y estrategia de puntos.
- `TorneosDeportivos.Application`: casos de uso (inscribir, programar, registrar resultado, tabla).
- `TorneosDeportivos.Infrastructure`: `AppDbContext`, mapeo a SQL Server y migraciones.
- `TorneosDeportivos.Api`: endpoints REST, login JWT y roles.
- `TorneosDeportivos.Web`: pantallas Razor Pages (Inicio, Equipos, Partidos, Tabla).
- `TorneosDeportivos.Tests`: 12 pruebas xUnit.

## Requisitos
SDK de .NET 10 y SQL Server (Express o LocalDB) en `localhost`.

## Cómo ejecutar
1. Ajustar, si hace falta, la cadena de conexión en `TorneosDeportivos.Api/appsettings.json`
   (por defecto: `Server=localhost;Database=INF5130_TF27_App;Trusted_Connection=True;TrustServerCertificate=True;`).
2. Iniciar la API (aplica las migraciones y carga los datos de demostración al arrancar):
   `dotnet run --project TorneosDeportivos.Api`  → https://localhost:7001
3. En otra terminal, iniciar la Web:
   `dotnet run --project TorneosDeportivos.Web`  → https://localhost:7200

## Base de datos
Las migraciones construyen una base vacía llamada `INF5130_TF27_App` con las tablas del dominio y las de Identity.
Los scripts originales del maestro (carpeta `database/` del paquete INF5130_TF27.zip) se usaron solo como referencia del esquema inicial; esta solución usa una base separada creada desde las migraciones.
Para reconstruirla desde cero con la herramienta de EF:
`dotnet ef database update --project TorneosDeportivos.Infrastructure --startup-project TorneosDeportivos.Api`

## Usuarios de demostración
| Rol | Correo | Contraseña |
|---|---|---|
| Administrador | admin@torneos.local | Admin123! |
| Gestor | gestor@torneos.local | Gestor123! |

El Administrador gestiona equipos, jugadores e inscripciones. El Gestor puede consultar, programar partidos y registrar resultados.

## Pruebas
`dotnet test TorneosDeportivos.Tests` (12 pruebas: 5 de Domain, 5 de Application y 2 de Infrastructure).
Las 2 de Infrastructure usan SQL Server local y crean la base `INF5130_TF27_Pruebas`.

## Decisiones de diseño
- El `Equipo` protege su propia plantilla (encapsulamiento): mínimo de 2 jugadores, dorsal único y plantilla cerrada al inscribirse.
- El estado del `Partido` se deduce de si tiene resultado.
- Los puntos se calculan con una estrategia (`IEstrategiaPuntos`), fácil de cambiar.
- Registrar un resultado guarda el marcador y la clasificación de ambos equipos en una sola transacción.
- La base de datos refuerza las reglas con índices únicos (dorsal, pareja de equipos, un resultado por partido) y `rowversion` para la concurrencia.

## Uso de inteligencia artificial
- **Herramienta:** Claude (Anthropic).
- **Apoyo recibido:** orientación paso a paso para configurar el entorno (SQL Server, Visual Studio, Git), y propuesta de código para el Domain, Application, Api, Web y pruebas.
- **Verificaciones efectuadas:** compilación de la solución, ejecución de las 12 pruebas, comprobación manual de los flujos en la Web (inscripción, programación, resultado y tabla) con ambos roles, y revisión del código para poder explicarlo en la defensa.