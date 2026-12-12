using SistemaParqueos.Models.Entidades;

namespace SistemaParqueos.Repositories.Interfaces;

public interface IUsuarioRepository
{
    Task<PRQUsuarios?> ObtenerPorIdAsync(int id);

    Task<PRQUsuarios?> ObtenerPorIdentificadorAsync(
        string proveedor,
        string identificadorExterno);

    Task<List<PRQUsuarios>> ConsultarAsync();

    Task<List<PRQRoles>> ConsultarRolesAsync();

    Task<List<string>> ObtenerRolesAsync(int idUsuario);

    Task<int> RegistrarAsync(PRQUsuarios entidad);

    Task<bool> AsignarRolAsync(int idUsuario, string rol);
}
