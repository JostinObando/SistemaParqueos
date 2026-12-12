using System.Text.Json;
using SistemaParqueos.Models.Entidades;
using SistemaParqueos.Models.Personalizados;
using SistemaParqueos.Repositories.Interfaces;

namespace SistemaParqueos.Repositories.Json;

public partial class IngresoRepositoryJson : IIngresoRepository
{
    private readonly string _carpeta;

    public IngresoRepositoryJson(IWebHostEnvironment entorno)
    {
        _carpeta = Path.Combine(entorno.ContentRootPath, "DatosJson");
    }

    private async Task<List<T>> LeerAsync<T>(string archivo)
    {
        var ruta = Path.Combine(_carpeta, archivo);
        var json = await File.ReadAllTextAsync(ruta);

        return JsonSerializer.Deserialize<List<T>>(json) ?? new();
    }

    private async Task<List<PRQIngresos>> ObtenerIngresosAsync()
    {
        var ingresos = await LeerAsync<PRQIngresos>("ingresos.json");
        var autos = await LeerAsync<PRQAutomoviles>("automoviles.json");
        var parqueos = await LeerAsync<PRQParqueos>("parqueos.json");

        foreach (var ingreso in ingresos)
        {
            ingreso.IdAutomovilNavigation = autos.FirstOrDefault(
                x => x.Id == ingreso.IdAutomovil)!;

            ingreso.IdParqueoNavigation = parqueos.FirstOrDefault(
                x => x.Id == ingreso.IdParqueo)!;
        }

        return ingresos;
    }

    public async Task<PRQIngresos?> ObtenerPorIdAsync(int consecutivo)
    {
        var ingresos = await ObtenerIngresosAsync();

        return ingresos.FirstOrDefault(
            x => x.Consecutivo == consecutivo);
    }

    public async Task<decimal?> ObtenerPrecioPorHoraPorParqueo(int idParqueo)
    {
        var parqueos = await LeerAsync<PRQParqueos>("parqueos.json");

        return parqueos
            .Where(x => x.Id == idParqueo)
            .Select(x => (decimal?)x.PrecioPorHora)
            .FirstOrDefault();
    }

    public async Task<List<PRQIngresos>> ConsultarPorTipoAsync(
        string tipo, DateTime fechaInicio, DateTime fechaFin)
    {
        var ingresos = await ObtenerIngresosAsync();

        var resultado = ingresos
            .Where(x =>
                x.IdAutomovilNavigation != null &&
                x.IdAutomovilNavigation.Tipo.Contains(
                    tipo, StringComparison.OrdinalIgnoreCase) &&
                x.FechaHoraEntrada >= fechaInicio &&
                x.FechaHoraEntrada <= fechaFin)
            .OrderBy(x => x.FechaHoraEntrada)
            .ToList();

        await CompletarPreciosAsync(resultado);

        return resultado;
    }

    public async Task<List<PRQIngresos>> ConsultarPorProvinciaAsync(
        string provincia, DateTime fechaInicio, DateTime fechaFin)
    {
        var ingresos = await ObtenerIngresosAsync();

        var resultado = ingresos
            .Where(x =>
                x.IdParqueoNavigation != null &&
                x.IdParqueoNavigation.Provincia.Contains(
                    provincia, StringComparison.OrdinalIgnoreCase) &&
                x.FechaHoraEntrada >= fechaInicio &&
                x.FechaHoraEntrada <= fechaFin)
            .OrderBy(x => x.FechaHoraEntrada)
            .ToList();

        await CompletarPreciosAsync(resultado);

        return resultado;
    }

    public async Task<List<EstadisticaHora>> ConsultarEstadisticasAsync(
        int idParqueo, DateTime fecha, bool entradas)
    {
        var inicio = fecha.Date;
        var fin = inicio.AddDays(1);

        var ingresos = await ObtenerIngresosAsync();

        var registros = ingresos
            .Where(x =>
                x.IdParqueo == idParqueo &&
                x.IdAutomovilNavigation != null)
            .Select(x => new
            {
                FechaHora = entradas
                    ? (DateTime?)x.FechaHoraEntrada
                    : x.FechaHoraSalida,
                x.IdAutomovilNavigation.Tipo
            })
            .Where(x =>
                x.FechaHora.HasValue &&
                x.FechaHora.Value >= inicio &&
                x.FechaHora.Value < fin)
            .Select(x => (x.FechaHora!.Value.Hour, x.Tipo))
            .ToList();

        return AgruparPorHora(registros);
    }

    private static List<EstadisticaHora> AgruparPorHora(
        List<(int Hora, string Tipo)> registros)
    {
        return Enumerable.Range(0, 24)
            .Select(hora =>
            {
                var grupo = registros
                    .Where(x => x.Hora == hora)
                    .ToList();

                var sedan = grupo.Count(x => x.Tipo.Equals(
                    "Sedan", StringComparison.OrdinalIgnoreCase));

                var cuatroPorCuatro = grupo.Count(x => x.Tipo.Equals(
                    "4x4", StringComparison.OrdinalIgnoreCase));

                return new EstadisticaHora
                {
                    Hora = hora,
                    Total = grupo.Count,
                    Sedan = sedan,
                    CuatroPorCuatro = cuatroPorCuatro,
                    Otros = grupo.Count - sedan - cuatroPorCuatro
                };
            })
            .ToList();
    }

    private async Task CompletarPreciosAsync(List<PRQIngresos> ingresos)
    {
        foreach (var grupo in ingresos.GroupBy(x => x.IdParqueo))
        {
            var precio = await ObtenerPrecioPorHoraPorParqueo(grupo.Key);

            if (!precio.HasValue)
                continue;

            foreach (var ingreso in grupo)
                ingreso.IdParqueoNavigation.PrecioPorHora = precio.Value;
        }
    }
}

