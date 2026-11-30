using ConsultasPlan.Common;
using ConsultasPlan.Contracts.Afiliados;
using ConsultasPlan.Contracts.Cupos;
using ConsultasPlan.Data;
using ConsultasPlan.Logging;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public interface IAfiliadoService
{
    Task<IReadOnlyList<AfiliadoResponse>> ListarAsync(CancellationToken ct);
    Task<AfiliadoResponse> ObtenerAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<ResumenCupoResponse>> ObtenerCuposAsync(int id, int? anio, CancellationToken ct);
    Task<AfiliadoResponse> CrearAsync(AfiliadoRequest request, CancellationToken ct);
    Task<AfiliadoResponse> ActualizarAsync(int id, AfiliadoRequest request, CancellationToken ct);
    Task DarDeBajaAsync(int id, CancellationToken ct);
    Task<AfiliadoResponse> ReactivarAsync(ReactivarAfiliadoRequest request, CancellationToken ct);
}

public sealed class AfiliadoService(
    AppDbContext db,
    ICupoConsultasService cupos,
    IRelojNegocio reloj,
    ILogger<AfiliadoService> logger) : IAfiliadoService
{
    public async Task<IReadOnlyList<AfiliadoResponse>> ListarAsync(CancellationToken ct)
    {
        var afiliados = await db.Afiliados
            .AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.NombreCompleto)
            .ToListAsync(ct);

        var resumenes = await cupos.ResumirAsync(afiliados.Select(a => a.Id).ToList(), reloj.AhoraLocal.Year, ct);
        return afiliados.Select(a => a.ARespuesta(resumenes[a.Id])).ToList();
    }

    public async Task<AfiliadoResponse> ObtenerAsync(int id, CancellationToken ct)
    {
        var afiliado = await BuscarActivoAsync(id, ct);
        return await ConCuposAsync(afiliado, ct);
    }

    public async Task<IReadOnlyList<ResumenCupoResponse>> ObtenerCuposAsync(int id, int? anio, CancellationToken ct)
    {
        var afiliado = await BuscarActivoAsync(id, ct);
        var resumenes = await cupos.ResumirAsync([afiliado.Id], anio ?? reloj.AhoraLocal.Year, ct);
        return resumenes[afiliado.Id].Select(ResumenCupoResponse.Desde).ToList();
    }

    public async Task<AfiliadoResponse> CrearAsync(AfiliadoRequest request, CancellationToken ct)
    {
        var dni = request.Dni.Trim();
        var existente = await db.Afiliados.AsNoTracking().FirstOrDefaultAsync(a => a.DNI == dni, ct);
        if (existente is not null)
        {
            throw new NegocioException(existente.IsActive ? ErroresNegocio.DniDuplicado : ErroresNegocio.DniDeAfiliadoDadoDeBaja);
        }

        var afiliado = new Afiliado
        {
            Plan = PlanesCobertura.Integral,
            CreatedAt = reloj.AhoraUtc,
            IsActive = true
        };
        AplicarDatos(afiliado, request);

        db.Afiliados.Add(afiliado);
        await db.SaveChangesAsync(ct);

        Log.AfiliadoCreado(logger, afiliado.Id);
        return await ConCuposAsync(afiliado, ct);
    }

    public async Task<AfiliadoResponse> ActualizarAsync(int id, AfiliadoRequest request, CancellationToken ct)
    {
        var afiliado = await BuscarActivoAsync(id, ct);
        await ValidarDniDisponibleAsync(request.Dni.Trim(), afiliado.Id, ct);

        AplicarDatos(afiliado, request);
        await db.SaveChangesAsync(ct);

        Log.AfiliadoActualizado(logger, afiliado.Id);
        return await ConCuposAsync(afiliado, ct);
    }

    public async Task DarDeBajaAsync(int id, CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var afiliado = await BuscarActivoAsync(id, ct);

        var ahora = reloj.AhoraLocal;
        var tieneConsultasActivas = await db.Consultas.AnyAsync(c =>
            c.AfiliadoId == afiliado.Id
            && c.FechaHora > ahora
            && MaquinaEstadosConsulta.EstadosActivos.Contains(c.Estado), ct);
        if (tieneConsultasActivas)
        {
            throw new NegocioException(ErroresNegocio.AfiliadoConConsultasActivas);
        }

        afiliado.IsActive = false;
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        Log.AfiliadoDadoDeBaja(logger, afiliado.Id);
    }

    public async Task<AfiliadoResponse> ReactivarAsync(ReactivarAfiliadoRequest request, CancellationToken ct)
    {
        var dni = request.Dni.Trim();
        var afiliado = await db.Afiliados.FirstOrDefaultAsync(a => a.DNI == dni, ct)
            ?? throw new NegocioException(ErroresNegocio.AfiliadoNoEncontrado);
        if (afiliado.IsActive)
        {
            throw new NegocioException(ErroresNegocio.AfiliadoYaActivo);
        }

        afiliado.IsActive = true;
        await db.SaveChangesAsync(ct);

        Log.AfiliadoReactivado(logger, afiliado.Id);
        return await ConCuposAsync(afiliado, ct);
    }

    private static void AplicarDatos(Afiliado afiliado, AfiliadoRequest request)
    {
        afiliado.NombreCompleto = TextoNormalizado.ColapsarEspacios(request.NombreCompleto);
        afiliado.DNI = request.Dni.Trim();
        afiliado.Email = request.Email.Trim().ToLowerInvariant();
        afiliado.Telefono = request.Telefono.Trim();
    }

    private async Task ValidarDniDisponibleAsync(string dni, int? idExcluido, CancellationToken ct)
    {
        var duplicado = await db.Afiliados.AnyAsync(a => a.DNI == dni && a.Id != idExcluido, ct);
        if (duplicado)
        {
            throw new NegocioException(ErroresNegocio.DniDuplicado);
        }
    }

    private async Task<Afiliado> BuscarActivoAsync(int id, CancellationToken ct) =>
        await db.Afiliados.FirstOrDefaultAsync(a => a.Id == id && a.IsActive, ct)
        ?? throw new NegocioException(ErroresNegocio.AfiliadoNoEncontrado);

    private async Task<AfiliadoResponse> ConCuposAsync(Afiliado afiliado, CancellationToken ct)
    {
        var resumenes = await cupos.ResumirAsync([afiliado.Id], reloj.AhoraLocal.Year, ct);
        return afiliado.ARespuesta(resumenes[afiliado.Id]);
    }
}
