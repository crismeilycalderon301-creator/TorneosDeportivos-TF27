using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Application;
using TorneosDeportivos.Infrastructure;

namespace TorneosDeportivos.Api;

public static class Semilla
{
    public static async Task EjecutarAsync(IServiceProvider servicios)
    {
        using var alcance = servicios.CreateScope();
        var sp = alcance.ServiceProvider;

        var db = sp.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { Roles.Administrador, Roles.Gestor })
            if (!await roles.RoleExistsAsync(rol))
                await roles.CreateAsync(new IdentityRole(rol));

        var usuarios = sp.GetRequiredService<UserManager<IdentityUser>>();
        await CrearUsuarioAsync(usuarios, "admin@torneos.local", "Admin123!", Roles.Administrador);
        await CrearUsuarioAsync(usuarios, "gestor@torneos.local", "Gestor123!", Roles.Gestor);

        if (await db.Equipos.AnyAsync()) return;

        var liga = sp.GetRequiredService<LigaServicio>();

        var halcones = await EquipoAsync(liga, "Halcones del Este", ("Lucía Reyes", 7), ("Mateo Núñez", 10));
        var leones = await EquipoAsync(liga, "Leones del Sur", ("Elena Cruz", 9), ("Bruno Peña", 11));
        var atleticos = await EquipoAsync(liga, "Atléticos del Norte", ("Ana Mora", 4), ("Daniel Soto", 8));
        var titanes = await EquipoAsync(liga, "Titanes del Ozama", ("Sofía Díaz", 6), ("Luis Gil", 12));

        // Estrellas del Valle queda en borrador con un solo jugador (para la demostración)
        var estrellas = await liga.CrearEquipoAsync(new EquipoInput("Estrellas del Valle"));
        await liga.AgregarJugadorAsync(estrellas.Id, new JugadorInput("Isabel Ramos", 14));

        var p1 = await liga.ProgramarPartidoAsync(new PartidoInput(halcones, leones, "2026-11-07", "15:00"));
        var p2 = await liga.ProgramarPartidoAsync(new PartidoInput(atleticos, titanes, "2026-11-07", "15:00"));
        await liga.ProgramarPartidoAsync(new PartidoInput(halcones, atleticos, "2026-11-14", "15:00"));
        await liga.ProgramarPartidoAsync(new PartidoInput(leones, titanes, "2026-11-14", "15:00"));

        await liga.RegistrarResultadoAsync(p1.Id, new ResultadoInput(2, 1));
        await liga.RegistrarResultadoAsync(p2.Id, new ResultadoInput(0, 0));
    }

    private static async Task<int> EquipoAsync(LigaServicio liga, string nombre, params (string Nombre, int Dorsal)[] jugadores)
    {
        var equipo = await liga.CrearEquipoAsync(new EquipoInput(nombre));
        foreach (var j in jugadores)
            await liga.AgregarJugadorAsync(equipo.Id, new JugadorInput(j.Nombre, j.Dorsal));
        await liga.InscribirEquipoAsync(equipo.Id);
        return equipo.Id;
    }

    private static async Task CrearUsuarioAsync(UserManager<IdentityUser> usuarios, string email, string contrasena, string rol)
    {
        if (await usuarios.FindByEmailAsync(email) is not null) return;
        var usuario = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var resultado = await usuarios.CreateAsync(usuario, contrasena);
        if (resultado.Succeeded) await usuarios.AddToRoleAsync(usuario, rol);
    }
}
