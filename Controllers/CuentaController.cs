using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaParqueos.Models.Entidades;
using SistemaParqueos.Models.Personalizados;
using SistemaParqueos.Repositories.Interfaces;

namespace SistemaParqueos.Controllers;

public class CuentaController : Controller
{
    private const string Proveedor = "Google";

    private readonly IUsuarioRepository _usuarios;
    private readonly IConfiguration _configuracion;

    public CuentaController(
        IUsuarioRepository usuarios,
        IConfiguration configuracion)
    {
        _usuarios = usuarios;
        _configuracion = configuracion;
    }

    [HttpGet]
    public IActionResult IniciarSesion(string? returnUrl)
    {
        ViewData["Title"] = "Iniciar sesión";
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpGet]
    public IActionResult Registrarse(string? returnUrl)
    {
        ViewData["Title"] = "Registrarse";
        ViewData["ReturnUrl"] = returnUrl;
        return View("IniciarSesion");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Google(string? returnUrl)
    {
        var propiedades = new AuthenticationProperties
        {
            RedirectUri = Url.Action(nameof(Respuesta), new { returnUrl })
        };

        return Challenge(propiedades, Proveedor);
    }

    [HttpGet]
    public async Task<IActionResult> Respuesta(string? returnUrl)
    {
        var resultado = await HttpContext.AuthenticateAsync("Externa");

        if (!resultado.Succeeded)
            return RedirectToAction(nameof(IniciarSesion));

        var externo = resultado.Principal;
        var identificador = externo.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var usuario = await _usuarios.ObtenerPorIdentificadorAsync(
            Proveedor, identificador);

        if (usuario == null)
        {
            var id = await _usuarios.RegistrarAsync(new PRQUsuarios
            {
                Proveedor = Proveedor,
                IdentificadorExterno = identificador,
                Correo = externo.FindFirstValue(ClaimTypes.Email) ?? "",
                Nombre = externo.FindFirstValue(ClaimTypes.Name) ?? ""
            });

            usuario = (await _usuarios.ObtenerPorIdAsync(id))!;
            TempData["Mensaje"] = "Usuario registrado correctamente.";
        }

        var roles = await _usuarios.ObtenerRolesAsync(usuario.Id);

        var administradorInicial = _configuracion["Seguridad:AdministradorInicial"];

        if (!string.IsNullOrWhiteSpace(administradorInicial) &&
            externo.FindFirstValue("email_verified") == "true" &&
            string.Equals(usuario.Correo, administradorInicial, StringComparison.OrdinalIgnoreCase) &&
            !roles.Contains(RolesSistema.Administrador))
        {
            await _usuarios.AsignarRolAsync(usuario.Id, RolesSistema.Administrador);
            roles = await _usuarios.ObtenerRolesAsync(usuario.Id);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.Nombre),
            new(ClaimTypes.Email, usuario.Correo)
        };

        claims.AddRange(roles.Select(x => new Claim(ClaimTypes.Role, x)));

        var identidad = new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad));

        await HttpContext.SignOutAsync("Externa");

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Perfil));
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Perfil()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var usuario = await _usuarios.ObtenerPorIdAsync(id);

        if (usuario == null)
            return RedirectToAction(nameof(IniciarSesion));

        ViewData["Roles"] = await _usuarios.ObtenerRolesAsync(id);
        return View(usuario);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CerrarSesion()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccesoDenegado()
    {
        return View();
    }
}
