using Microsoft.AspNetCore.Identity;

namespace OnlineBookstore.Infraestructura;

public static class AdministracionCuentas
{
    public const string Rol = "Administrador";

    public static async Task<int> AsignarRolAsync(IServiceProvider servicios, string correo)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roles = alcance.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        var usuario = await usuarios.FindByNameAsync(correo.Trim());
        if (usuario is null)
        {
            Console.Error.WriteLine("No se encontró la cuenta. Regístrala antes de asignarle el rol.");
            return 1;
        }

        if (!await roles.RoleExistsAsync(Rol))
        {
            var creado = await roles.CreateAsync(new IdentityRole(Rol));
            if (!creado.Succeeded && !await roles.RoleExistsAsync(Rol))
            {
                return RegistrarError("No se pudo crear el rol", creado);
            }
        }

        if (!await usuarios.IsInRoleAsync(usuario, Rol))
        {
            var asignado = await usuarios.AddToRoleAsync(usuario, Rol);
            if (!asignado.Succeeded && !await usuarios.IsInRoleAsync(usuario, Rol))
            {
                return RegistrarError("No se pudo asignar el rol", asignado);
            }
        }

        Console.WriteLine("La cuenta tiene el rol Administrador. Cierra la sesión y vuelve a entrar para actualizar los permisos.");
        return 0;
    }

    private static int RegistrarError(string mensaje, IdentityResult resultado)
    {
        Console.Error.WriteLine($"{mensaje} ({string.Join(", ", resultado.Errors.Select(error => error.Code))}).");
        return 1;
    }
}
