using ConsultasPlan.Configuration;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Services;

public interface IRelojNegocio
{
    DateTime AhoraUtc { get; }
    DateTime AhoraLocal { get; }
    DateTime NormalizarFechaHoraLocal(DateTime fechaHora);
}

public sealed class RelojNegocio(TimeProvider timeProvider, IOptions<AgendaOptions> opciones) : IRelojNegocio
{
    private readonly TimeZoneInfo _zonaHoraria = TimeZoneInfo.FindSystemTimeZoneById(opciones.Value.ZonaHoraria);

    public DateTime AhoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    public DateTime AhoraLocal => SinZona(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _zonaHoraria).DateTime);

    public DateTime NormalizarFechaHoraLocal(DateTime fechaHora)
    {
        var local = fechaHora.Kind switch
        {
            DateTimeKind.Utc => TimeZoneInfo.ConvertTimeFromUtc(fechaHora, _zonaHoraria),
            DateTimeKind.Local => TimeZoneInfo.ConvertTime(fechaHora, TimeZoneInfo.Local, _zonaHoraria),
            _ => fechaHora
        };

        return new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0, DateTimeKind.Unspecified);
    }

    private static DateTime SinZona(DateTime fecha) => DateTime.SpecifyKind(fecha, DateTimeKind.Unspecified);
}
