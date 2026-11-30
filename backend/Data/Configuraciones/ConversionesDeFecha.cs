using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ConsultasPlan.Data.Configuraciones;

public static class ConversionesDeFecha
{
    public static readonly ValueConverter<DateTime, DateTime> Utc = new(
        fecha => fecha.Kind == DateTimeKind.Utc ? fecha : DateTime.SpecifyKind(fecha, DateTimeKind.Utc),
        fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc));
}
