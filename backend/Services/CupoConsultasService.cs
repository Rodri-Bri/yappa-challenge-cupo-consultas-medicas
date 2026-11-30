using ConsultasPlan.Common;
using ConsultasPlan.Configuration;
using ConsultasPlan.Data;
using ConsultasPlan.Models;
using ConsultasPlan.Models.Cupos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Services;

public interface ICupoConsultasService
{
    Task ValidarDisponibilidadAsync(int afiliadoId, string especialidad, ModalidadConsulta modalidad, DateTime fechaHora, CancellationToken ct);
    Task<IReadOnlyDictionary<int, IReadOnlyList<ResumenCupo>>> ResumirAsync(IReadOnlyCollection<int> afiliadoIds, int anio, CancellationToken ct);
}

public sealed class CupoConsultasService(AppDbContext db, IOptions<CupoConsultasOptions> opciones, IRelojNegocio reloj) : ICupoConsultasService
{
    private readonly IReadOnlyList<ReglaCupo> _reglas = opciones.Value.ReglasDeDominio;

    public async Task ValidarDisponibilidadAsync(
        int afiliadoId, string especialidad, ModalidadConsulta modalidad, DateTime fechaHora, CancellationToken ct)
    {
        var reglasAplicables = _reglas.Where(regla => regla.Aplica(especialidad, modalidad)).ToList();
        if (reglasAplicables.Count == 0)
        {
            return;
        }

        var historial = await ObtenerHistorialAsync([afiliadoId], fechaHora.Year, ct);
        var consultas = historial.Select(item => item.Consulta).ToList();

        var error = reglasAplicables
            .Select(regla => PoliticaCupo.Evaluar(regla, consultas, fechaHora))
            .FirstOrDefault(resultado => resultado is not null);
        if (error is not null)
        {
            throw new NegocioException(error);
        }
    }

    public async Task<IReadOnlyDictionary<int, IReadOnlyList<ResumenCupo>>> ResumirAsync(
        IReadOnlyCollection<int> afiliadoIds, int anio, CancellationToken ct)
    {
        var historial = await ObtenerHistorialAsync(afiliadoIds, anio, ct);
        var porAfiliado = historial.ToLookup(item => item.AfiliadoId, item => item.Consulta);
        var ahora = reloj.AhoraLocal;

        return afiliadoIds.Distinct().ToDictionary(
            afiliadoId => afiliadoId,
            afiliadoId => (IReadOnlyList<ResumenCupo>)_reglas
                .Select(regla => PoliticaCupo.Resumir(regla, porAfiliado[afiliadoId], anio, ahora))
                .ToList());
    }

    private async Task<List<(int AfiliadoId, ConsultaComputable Consulta)>> ObtenerHistorialAsync(
        IReadOnlyCollection<int> afiliadoIds, int anio, CancellationToken ct)
    {
        var desde = new DateTime(anio, 1, 1);
        var hasta = desde.AddYears(1);

        var filas = await db.Consultas
            .AsNoTracking()
            .Where(c => c.AfiliadoId != null && afiliadoIds.Contains(c.AfiliadoId.Value))
            .Where(c => c.FechaHora >= desde && c.FechaHora < hasta)
            .Select(c => new
            {
                AfiliadoId = c.AfiliadoId!.Value,
                c.FechaHora,
                c.Estado,
                c.Modalidad,
                Especialidad = c.Profesional!.Especialidad
            })
            .ToListAsync(ct);

        return filas
            .Select(f => (f.AfiliadoId, new ConsultaComputable(f.FechaHora, f.Estado, f.Modalidad, f.Especialidad)))
            .ToList();
    }
}
