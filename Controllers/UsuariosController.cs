using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaParqueos.Models.Personalizados;
using SistemaParqueos.Repositories.Interfaces;

namespace SistemaParqueos.Controllers;

[Authorize(Policy = PoliticasSistema.Administrador)]
public class UsuariosController : Controller
{
    private readonly IUsuarioRepository _usuarios;

    public UsuariosController(IUsuarioRepository usuarios)
    {
        _usuarios = usuarios;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewData["Roles"] = await _usuarios.ConsultarRolesAsync();
        return View(await _usuarios.ConsultarAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsignarRol(int id, string rol)
    {
        var asignado = await _usuarios.AsignarRolAsync(id, rol);

        TempData[asignado ? "Exito" : "Error"] = asignado
            ? "Perfil actualizado correctamente."
            : "No se pudo actualizar el perfil.";

        return RedirectToAction(nameof(Index));
    }
}
