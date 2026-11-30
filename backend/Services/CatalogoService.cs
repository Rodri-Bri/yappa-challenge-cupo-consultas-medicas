using ConsultasPlan.Contracts.Catalogos;
using ConsultasPlan.Data;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public interface ICatalogoService
{
    Task<IReadOnlyList<SedeResponse>> ListarSedesAsync(CancellationToken ct);
    Task<IReadOnlyList<ProfesionalResponse>> ListarProfesionalesAsync(CancellationToken ct);
}

public sealed class CatalogoService(AppDbContext db) : ICatalogoService
{
    public async Task<IReadOnlyList<SedeResponse>> ListarSedesAsync(CancellationToken ct)
    {
        var sedes = await db.Sedes.AsNoTracking().OrderBy(s => s.Nombre).ToListAsync(ct);
        return sedes.Select(s => s.ARespuesta()).ToList();
    }

    public async Task<IReadOnlyList<ProfesionalResponse>> ListarProfesionalesAsync(CancellationToken ct)
    {
        var profesionales = await db.Profesionales
            .AsNoTracking()
            .Include(p => p.Sede)
            .OrderBy(p => p.Especialidad)
            .ThenBy(p => p.NombreCompleto)
            .ToListAsync(ct);
        return profesionales.Select(p => p.ARespuesta()).ToList();
    }
}
