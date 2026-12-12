using System.Text.Json;
using SistemaParqueos.Models.Entidades;
using SistemaParqueos.Models.Personalizados;
using SistemaParqueos.Repositories.Interfaces;

namespace SistemaParqueos.Repositories.Json;

public class UsuarioRepositoryJson : IUsuarioRepository
{
    private static readonly SemaphoreSlim Bloqueo = new(1, 1);

    private readonly string _carpeta;

    public UsuarioRepositoryJson(IWebHostEnvironment entorno)
    {
        _carpeta = Path.Combine(entorno.ContentRootPath, "DatosJson");
    }

    private async Task<List<T>> LeerAsync<T>(string archivo)
    {
        var ruta = Path.Combine(_carpeta, archivo);

        if (!File.Exists(ruta))
            return new();

        var json = await File.ReadAllTextAsync(ruta);

        return JsonSerializer.Deserialize<List<T>>(json) ?? new();
    }

    private async Task GuardarAsync(string archivo, object contenido)
    {
        var json = JsonSerializer.Serialize(
            contenido,
            new JsonSerializerOptions { WriteIndented = true });

        await File.WriteAllTextAsync(Path.Combine(_carpeta, archivo), json);
    }

    private async Task GuardarUsuariosAsync(List<PRQUsuarios> datos)
    {
        await GuardarAsync("usuarios.json", datos.Select(x => new
        {
            x.Id,
            x.Proveedor,
            x.IdentificadorExterno,
            x.Correo,
            x.Nombre,
            x.FechaRegistro
        }));
    }

    private async Task GuardarUsuariosRolesAsync(List<PRQUsuariosRoles> datos)
    {
        await GuardarAsync("usuariosroles.json", datos.Select(x => new
        {
            x.IdUsuario,
            x.IdRol
        }));
    }

    public async Task<PRQUsuarios?> ObtenerPorIdAsync(int id)
    {
        var registros = await LeerAsync<PRQUsuarios>("usuarios.json");
        return registros.FirstOrDefault(x => x.Id == id);
    }

    public async Task<PRQUsuarios?> ObtenerPorIdentificadorAsync(
        string proveedor,
        string identificadorExterno)
    {
        var registros = await LeerAsync<PRQUsuarios>("usuarios.json");

        return registros.FirstOrDefault(x =>
            x.Proveedor == proveedor &&
            x.IdentificadorExterno == identificadorExterno);
    }

    public async Task<List<PRQUsuarios>> ConsultarAsync()
    {
        var usuarios = await LeerAsync<PRQUsuarios>("usuarios.json");
        var roles = await LeerAsync<PRQRoles>("roles.json");
        var usuariosRoles = await LeerAsync<PRQUsuariosRoles>("usuariosroles.json");

        foreach (var usuarioRol in usuariosRoles)
            usuarioRol.IdRolNavigation = roles.First(x => x.Id == usuarioRol.IdRol);

        foreach (var usuario in usuarios)
            usuario.PRQUsuariosRoles = usuariosRoles
                .Where(x => x.IdUsuario == usuario.Id)
                .ToList();

        return usuarios.OrderBy(x => x.Id).ToList();
    }

    public async Task<List<PRQRoles>> ConsultarRolesAsync()
    {
        var roles = await LeerAsync<PRQRoles>("roles.json");
        return roles.OrderBy(x => x.Id).ToList();
    }

    public async Task<List<string>> ObtenerRolesAsync(int idUsuario)
    {
        var roles = await LeerAsync<PRQRoles>("roles.json");
        var usuariosRoles = await LeerAsync<PRQUsuariosRoles>("usuariosroles.json");

        return usuariosRoles
            .Where(x => x.IdUsuario == idUsuario)
            .Join(roles, x => x.IdRol, x => x.Id, (x, r) => r.Nombre)
            .ToList();
    }

    public async Task<int> RegistrarAsync(PRQUsuarios entidad)
    {
        await Bloqueo.WaitAsync();

        try
        {
            var usuarios = await LeerAsync<PRQUsuarios>("usuarios.json");
            var roles = await LeerAsync<PRQRoles>("roles.json");
            var usuariosRoles = await LeerAsync<PRQUsuariosRoles>("usuariosroles.json");

            var rol = roles.First(x => x.Nombre == RolesSistema.ReadOnly);

            entidad.Id = usuarios.Count == 0 ? 1 : usuarios.Max(x => x.Id) + 1;
            entidad.FechaRegistro = DateTime.Now;

            usuarios.Add(entidad);
            usuariosRoles.Add(new PRQUsuariosRoles { IdUsuario = entidad.Id, IdRol = rol.Id });

            await GuardarUsuariosAsync(usuarios);
            await GuardarUsuariosRolesAsync(usuariosRoles);
            return entidad.Id;
        }
        finally
        {
            Bloqueo.Release();
        }
    }

    public async Task<bool> AsignarRolAsync(int idUsuario, string rol)
    {
        await Bloqueo.WaitAsync();

        try
        {
            var usuarios = await LeerAsync<PRQUsuarios>("usuarios.json");
            var roles = await LeerAsync<PRQRoles>("roles.json");
            var usuariosRoles = await LeerAsync<PRQUsuariosRoles>("usuariosroles.json");

            var nuevoRol = roles.FirstOrDefault(x => x.Nombre == rol);

            if (!usuarios.Any(x => x.Id == idUsuario) || nuevoRol == null)
                return false;

            usuariosRoles.RemoveAll(x => x.IdUsuario == idUsuario);
            usuariosRoles.Add(new PRQUsuariosRoles { IdUsuario = idUsuario, IdRol = nuevoRol.Id });

            await GuardarUsuariosRolesAsync(usuariosRoles);
            return true;
        }
        finally
        {
            Bloqueo.Release();
        }
    }
}
