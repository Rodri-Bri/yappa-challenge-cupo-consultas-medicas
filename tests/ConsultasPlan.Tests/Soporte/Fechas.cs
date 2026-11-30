using ConsultasPlan.Configuration;
using ConsultasPlan.Services;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace ConsultasPlan.Tests.Soporte;

public static class Fechas
{
    public const string ZonaHoraria = "America/Argentina/Buenos_Aires";

    public static readonly DateTimeOffset AhoraUtc = new(2026, 6, 15, 15, 0, 0, TimeSpan.Zero);

    public static readonly DateTime AhoraLocal = new(2026, 6, 15, 12, 0, 0);

    public static AgendaOptions Agenda() => new()
    {
        ZonaHoraria = ZonaHoraria,
        HorasMinimasCancelacion = 24,
        DiasMaximosAnticipacion = 365
    };

    public static FakeTimeProvider Reloj() => new(AhoraUtc);

    public static RelojNegocio RelojNegocio(TimeProvider? reloj = null) =>
        new(reloj ?? Reloj(), Options.Create(Agenda()));
}
