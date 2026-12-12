using Microsoft.EntityFrameworkCore;
using SistemaParqueos.Data;
using SistemaParqueos.Models.Entidades;
using SistemaParqueos.Models.Personalizados;
using SistemaParqueos.Repositories.Interfaces;

namespace SistemaParqueos.Repositories.BaseDatos;

public partial class IngresoRepositoryBD : IIngresoRepository
{
    private readonly ParqueosContext _context;

    public IngresoRepositoryBD(ParqueosContext context)
    {
        _context = context;
    }

    public async Task<PRQIngresos?> ObtenerPorIdAsync(int consecutivo)
    {
        return await ConsultaBase()
            .FirstOrDefaultAsync(x => x.Consecutivo == consecutivo);
    }

    public async Task<decimal?> ObtenerPrecioPorHoraPorParqueo(int idParqueo)
    {
        return await _context.Set<PRQParqueos>()
            .Where(x => x.Id == idParqueo)
            .Select(x => (decimal?)x.PrecioPorHora)
            .FirstOrDefaultAsync();
    }

    public async Task<List<PRQIngresos>> ConsultarPorTipoAsync(
        string tipo,
        DateTime fechaInicio,
        DateTime fechaFin)
    {
        var registros = await ConsultaBase()
            .Where(x =>
                EF.Functions.ILike(
                    x.IdAutomovilNavigation.Tipo,
                    $"%{tipo}%") &&
                x.FechaHoraEntrada >= fechaInicio &&
                x.FechaHoraEntrada <= fechaFin)
            .OrderBy(x => x.FechaHoraEntrada)
            .ToListAsync();

        await CompletarPreciosAsync(registros);

        return registros;
    }

    public async Task<List<PRQIngresos>> ConsultarPorProvinciaAsync(
        string provincia,
        DateTime fechaInicio,
        DateTime fechaFin)
    {
        var registros = await ConsultaBase()
            .Where(x =>
                EF.Functions.ILike(
                    x.IdParqueoNavigation.Provincia,
                    $"%{provincia}%") &&
                x.FechaHoraEntrada >= fechaInicio &&
                x.FechaHoraEntrada <= fechaFin)
            .OrderBy(x => x.FechaHoraEntrada)
            .ToListAsync();

        await CompletarPreciosAsync(registros);

        return registros;
    }

    public async Task<List<EstadisticaHora>> ConsultarEstadisticasAsync(
        int idParqueo,
        DateTime fecha,
        bool entradas)
    {
        var inicio = fecha.Date;
        var fin = inicio.AddDays(1);

        var registros = await _context.Set<PRQIngresos>()
            .AsNoTracking()
            .Where(x => x.IdParqueo == idParqueo)
            .Select(x => new
            {
                FechaHora = entradas
                    ? (DateTime?)x.FechaHoraEntrada
                    : x.FechaHoraSalida,
                x.IdAutomovilNavigation.Tipo
            })
            .Where(x =>
                x.FechaHora >= inicio &&
                x.FechaHora < fin)
            .ToListAsync();

        return AgruparPorHora(registros
            .Select(x => (x.FechaHora!.Value.Hour, x.Tipo))
            .ToList());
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

    private IQueryable<PRQIngresos> ConsultaBase()
    {
        return _context.Set<PRQIngresos>()
            .AsNoTracking()
            .Include(x => x.IdAutomovilNavigation)
            .Include(x => x.IdParqueoNavigation);
    }

    private async Task CompletarPreciosAsync(List<PRQIngresos> registros)
    {
        foreach (var grupo in registros.GroupBy(x => x.IdParqueo))
        {
            var precio = await ObtenerPrecioPorHoraPorParqueo(grupo.Key);

            if (!precio.HasValue)
                continue;

            foreach (var ingreso in grupo)
                ingreso.IdParqueoNavigation.PrecioPorHora = precio.Value;
        }
    }
}

