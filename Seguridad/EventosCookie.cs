using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using SistemaParqueos.Repositories.Interfaces;

namespace SistemaParqueos.Seguridad;

public class EventosCookie : CookieAuthenticationEvents
{
    private readonly IUsuarioRepository _usuarios;

    public EventosCookie(IUsuarioRepository usuarios)
    {
        _usuarios = usuarios;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var identificador = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(identificador, out var id) ||
            await _usuarios.ObtenerPorIdAsync(id) == null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        var roles = await _usuarios.ObtenerRolesAsync(id);
        var actuales = context.Principal!.FindAll(ClaimTypes.Role).Select(x => x.Value);

        if (roles.Order().SequenceEqual(actuales.Order()))
            return;

        var claims = context.Principal.Claims
            .Where(x => x.Type != ClaimTypes.Role)
            .Concat(roles.Select(x => new Claim(ClaimTypes.Role, x)));

        context.ReplacePrincipal(new ClaimsPrincipal(new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        context.ShouldRenew = true;
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (!EsApi(context.Request))
            return base.RedirectToLogin(context);

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (!EsApi(context.Request))
            return base.RedirectToAccessDenied(context);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    private static bool EsApi(HttpRequest request)
    {
        return request.Path.StartsWithSegments("/api");
    }
}
