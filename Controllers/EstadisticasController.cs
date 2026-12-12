using Microsoft.AspNetCore.Mvc;
using SistemaParqueos.Repositories.Interfaces;

namespace SistemaParqueos.Controllers;

public class EstadisticasController : Controller
{
    private readonly IParqueoRepository _parqueos;

    public EstadisticasController(IParqueoRepository parqueos)
    {
        _parqueos = parqueos;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var parqueos = await _parqueos.ConsultarAsync(
            null, null, null, null);

        return View(parqueos);
    }
}
