using System.Diagnostics;
using ConsultasPlan.Common;
using ConsultasPlan.Logging;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Web;

public sealed class ManejadorGlobalDeExcepciones(
    IProblemDetailsService problemDetails,
    ILogger<ManejadorGlobalDeExcepciones> logger) : IExceptionHandler
{
    private const int EstadoSolicitudCanceladaPorCliente = 499;
    private const int SqliteRestriccionUnica = 2067;
    private const int SqliteRestriccionClavePrimaria = 1555;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            Log.SolicitudCanceladaPorCliente(logger, traceId);
            httpContext.Response.StatusCode = EstadoSolicitudCanceladaPorCliente;
            return true;
        }

        var problema = exception switch
        {
            NegocioException negocio => DesdeErrorDeNegocio(negocio.Error, traceId),
            DbUpdateConcurrencyException => DesdeConflicto(ErroresNegocio.ModificacionConcurrente, traceId),
            DbUpdateException actualizacion when EsViolacionDeUnicidad(actualizacion) => DesdeConflicto(ErroresNegocio.DatosEnConflicto, traceId),
            BadHttpRequestException solicitud => FabricaProblemas.Crear(solicitud.StatusCode, TitulosProblema.SolicitudInvalida,
                MensajesHttp.SolicitudRechazada, CodigosHttp.SolicitudInvalida),
            _ => DesdeErrorInesperado(exception, traceId)
        };

        httpContext.Response.StatusCode = problema.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problema,
            Exception = exception
        });
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException excepcion) =>
        excepcion.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteRestriccionUnica or SqliteRestriccionClavePrimaria };

    private ProblemDetails DesdeErrorDeNegocio(ErrorNegocio error, string traceId)
    {
        Log.ReglaDeNegocioRechazada(logger, error.Codigo, traceId);
        var (status, titulo) = error.Tipo switch
        {
            TipoError.NoEncontrado => (StatusCodes.Status404NotFound, TitulosProblema.NoEncontrado),
            TipoError.Conflicto => (StatusCodes.Status409Conflict, TitulosProblema.Conflicto),
            _ => (StatusCodes.Status422UnprocessableEntity, TitulosProblema.ReglaDeNegocio)
        };
        return FabricaProblemas.Crear(status, titulo, error.Mensaje, error.Codigo);
    }

    private ProblemDetails DesdeConflicto(ErrorNegocio error, string traceId)
    {
        Log.ConflictoDeIntegridad(logger, error.Codigo, traceId);
        return FabricaProblemas.Crear(StatusCodes.Status409Conflict, TitulosProblema.Conflicto, error.Mensaje, error.Codigo);
    }

    private ProblemDetails DesdeErrorInesperado(Exception exception, string traceId)
    {
        Log.ErrorNoControlado(logger, exception, traceId);
        return FabricaProblemas.Crear(StatusCodes.Status500InternalServerError, TitulosProblema.ErrorInterno,
            MensajesHttp.ErrorInterno, CodigosHttp.ErrorInterno);
    }
}
