using ConsultasPlan.Common;
using ConsultasPlan.Configuration;
using ConsultasPlan.Contracts.Consultas;
using ConsultasPlan.Data;
using ConsultasPlan.Logging;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Services;

public interface IConsultaService
{
    Task<IReadOnlyList<ConsultaResponse>> ListarAsync(CancellationToken ct);
    Task<ConsultaDetalleResponse> ObtenerAsync(int id, CancellationToken ct);
    Task<ConsultaDetalleResponse> CrearAsync(CrearConsultaRequest request, CancellationToken ct);
    Task<ConsultaDetalleResponse> CambiarEstadoAsync(int id, EstadoConsulta destino, CancellationToken ct);
}

public sealed class ConsultaService(
    AppDbContext db,
    ICupoConsultasService cupos,
    IRelojNegocio reloj,
    IOptions<AgendaOptions> agenda,
    ILogger<ConsultaService> logger) : IConsultaService
{
    private readonly ReglasAgenda _reglas = agenda.Value.Reglas;

    public async Task<IReadOnlyList<ConsultaResponse>> ListarAsync(CancellationToken ct)
    {
        var consultas = await db.Consultas
            .AsNoTracking()
            .Include(c => c.Afiliado)
            .Include(c => c.Profesional)
            .OrderByDescending(c => c.FechaHora)
            .ToListAsync(ct);

        var ahora = reloj.AhoraLocal;
        return consultas.Select(c => c.ARespuesta(c.TransicionesPermitidas(ahora, _reglas))).ToList();
    }

    public async Task<ConsultaDetalleResponse> ObtenerAsync(int id, CancellationToken ct)
    {
        var consulta = await BuscarConDetalleAsync(id, ct);
        return consulta.ADetalle(consulta.TransicionesPermitidas(reloj.AhoraLocal, _reglas));
    }

    public async Task<ConsultaDetalleResponse> CrearAsync(CrearConsultaRequest request, CancellationToken ct)
    {
        var fechaHora = reloj.NormalizarFechaHoraLocal(request.FechaHora!.Value);
        var modalidad = request.Modalidad!.Value;

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        var afiliado = await db.Afiliados.FirstOrDefaultAsync(a => a.Id == request.AfiliadoId, ct)
            ?? throw new NegocioException(ErroresNegocio.AfiliadoReferenciadoInexistente);
        ValidarAfiliadoHabilitado(afiliado);

        var profesional = await db.Profesionales.FirstOrDefaultAsync(p => p.Id == request.ProfesionalId, ct)
            ?? throw new NegocioException(ErroresNegocio.ProfesionalReferenciadoInexistente);

        await ValidarHorarioLibreAsync(afiliado.Id, profesional.Id, fechaHora, ct);
        await cupos.ValidarDisponibilidadAsync(afiliado.Id, profesional.Especialidad, modalidad, fechaHora, ct);

        var consulta = Consulta.Agendar(afiliado.Id, profesional.Id, fechaHora, modalidad,
            TextoNormalizado.ColapsarEspacios(request.Motivo), reloj.AhoraUtc);
        db.Consultas.Add(consulta);
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        Log.ConsultaCreada(logger, consulta.Id, afiliado.Id);
        return await ObtenerAsync(consulta.Id, ct);
    }

    public async Task<ConsultaDetalleResponse> CambiarEstadoAsync(int id, EstadoConsulta destino, CancellationToken ct)
    {
        var consulta = await BuscarConDetalleAsync(id, ct);
        var estadoAnterior = consulta.Estado;
        var ahora = reloj.AhoraLocal;

        consulta.CambiarEstado(destino, ahora, _reglas);
        await db.SaveChangesAsync(ct);

        Log.EstadoConsultaActualizado(logger, consulta.Id, estadoAnterior.ToString(), destino.ToString());
        return consulta.ADetalle(consulta.TransicionesPermitidas(ahora, _reglas));
    }

    private static void ValidarAfiliadoHabilitado(Afiliado afiliado)
    {
        if (!afiliado.IsActive)
        {
            throw new NegocioException(ErroresNegocio.AfiliadoDadoDeBaja);
        }

        if (afiliado.Bloqueado)
        {
            throw new NegocioException(ErroresNegocio.AfiliadoBloqueado);
        }
    }

    private async Task ValidarHorarioLibreAsync(int afiliadoId, int profesionalId, DateTime fechaHora, CancellationToken ct)
    {
        var ocupadas = db.Consultas.Where(c => c.FechaHora == fechaHora && c.Estado != EstadoConsulta.Cancelado);

        if (await ocupadas.AnyAsync(c => c.ProfesionalId == profesionalId, ct))
        {
            throw new NegocioException(ErroresNegocio.HorarioProfesionalOcupado);
        }

        if (await ocupadas.AnyAsync(c => c.AfiliadoId == afiliadoId, ct))
        {
            throw new NegocioException(ErroresNegocio.HorarioAfiliadoOcupado);
        }
    }

    private async Task<Consulta> BuscarConDetalleAsync(int id, CancellationToken ct) =>
        await db.Consultas
            .Include(c => c.Afiliado)
            .Include(c => c.Profesional)
                .ThenInclude(p => p!.Sede)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new NegocioException(ErroresNegocio.ConsultaNoEncontrada);
}
