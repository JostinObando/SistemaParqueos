using Microsoft.EntityFrameworkCore;
using SistemaParqueos.Data;
using SistemaParqueos.Models.Entidades;
using SistemaParqueos.Models.Personalizados;
using SistemaParqueos.Repositories.Interfaces;

namespace SistemaParqueos.Repositories.BaseDatos;

public class UsuarioRepositoryBD : IUsuarioRepository
{
    private readonly ParqueosContext _context;

    public UsuarioRepositoryBD(ParqueosContext context)
    {
        _context = context;
    }

    public async Task<PRQUsuarios?> ObtenerPorIdAsync(int id)
    {
        return await _context.Set<PRQUsuarios>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<PRQUsuarios?> ObtenerPorIdentificadorAsync(
        string proveedor,
        string identificadorExterno)
    {
        return await _context.Set<PRQUsuarios>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Proveedor == proveedor &&
                x.IdentificadorExterno == identificadorExterno);
    }

    public async Task<List<PRQUsuarios>> ConsultarAsync()
    {
        return await _context.Set<PRQUsuarios>()
            .AsNoTracking()
            .Include(x => x.PRQUsuariosRoles)
            .ThenInclude(x => x.IdRolNavigation)
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    public async Task<List<PRQRoles>> ConsultarRolesAsync()
    {
        return await _context.Set<PRQRoles>()
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    public async Task<List<string>> ObtenerRolesAsync(int idUsuario)
    {
        return await _context.Set<PRQUsuariosRoles>()
            .AsNoTracking()
            .Where(x => x.IdUsuario == idUsuario)
            .Select(x => x.IdRolNavigation.Nombre)
            .ToListAsync();
    }

    public async Task<int> RegistrarAsync(PRQUsuarios entidad)
    {
        var rol = await _context.Set<PRQRoles>()
            .FirstAsync(x => x.Nombre == RolesSistema.ReadOnly);

        entidad.Id = 0;
        entidad.FechaRegistro = DateTime.Now;
        entidad.PRQUsuariosRoles = new List<PRQUsuariosRoles>
        {
            new() { IdRol = rol.Id }
        };

        _context.Set<PRQUsuarios>().Add(entidad);
        await _context.SaveChangesAsync();

        return entidad.Id;
    }

    public async Task<bool> AsignarRolAsync(int idUsuario, string rol)
    {
        var usuario = await _context.Set<PRQUsuarios>()
            .Include(x => x.PRQUsuariosRoles)
            .FirstOrDefaultAsync(x => x.Id == idUsuario);

        var nuevoRol = await _context.Set<PRQRoles>()
            .FirstOrDefaultAsync(x => x.Nombre == rol);

        if (usuario == null || nuevoRol == null)
            return false;

        usuario.PRQUsuariosRoles.Clear();
        usuario.PRQUsuariosRoles.Add(new PRQUsuariosRoles { IdRol = nuevoRol.Id });

        await _context.SaveChangesAsync();
        return true;
    }
}
