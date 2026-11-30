using ConsultasPlan.Common;

namespace ConsultasPlan.Models.Cupos;

public static class PoliticaCupo
{
    private const int MesesDelAnio = 12;

    public static ErrorNegocio? Evaluar(ReglaCupo regla, IEnumerable<ConsultaComputable> historial, DateTime fechaSolicitada)
    {
        var consumidasEnElAnio = ConsumidasEnElAnio(regla, historial, fechaSolicitada.Year);

        if (consumidasEnElAnio.Count >= regla.MaximoAnual)
        {
            return ErroresNegocio.CupoAnualAgotado(regla, fechaSolicitada.Year);
        }

        var consumidasEnElMes = consumidasEnElAnio.Count(fecha => fecha.Month == fechaSolicitada.Month);
        return consumidasEnElMes >= regla.MaximoMensual ? ErroresNegocio.CupoMensualAgotado(regla) : null;
    }

    public static ResumenCupo Resumir(ReglaCupo regla, IEnumerable<ConsultaComputable> historial, int anio, DateTime ahora)
    {
        var consumidas = ConsumidasEnElAnio(regla, historial, anio);
        var usosPorMes = consumidas.GroupBy(fecha => fecha.Month).ToDictionary(grupo => grupo.Key, grupo => grupo.Count());

        var primerMesAgendable = anio < ahora.Year ? MesesDelAnio + 1 : anio > ahora.Year ? 1 : ahora.Month;
        var lugaresEnMesesAgendables = Enumerable.Range(primerMesAgendable, MesesDelAnio + 1 - primerMesAgendable)
            .Sum(mes => Math.Max(0, regla.MaximoMensual - usosPorMes.GetValueOrDefault(mes)));
        var disponibles = Math.Min(Math.Max(0, regla.MaximoAnual - consumidas.Count), lugaresEnMesesAgendables);

        return new ResumenCupo(
            regla.Especialidad,
            regla.Modalidad,
            anio,
            regla.MaximoAnual,
            regla.MaximoMensual,
            consumidas.Count,
            disponibles,
            usosPorMes.Keys.Order().ToList(),
            usosPorMes.Where(uso => uso.Value >= regla.MaximoMensual).Select(uso => uso.Key).Order().ToList());
    }

    private static List<DateTime> ConsumidasEnElAnio(ReglaCupo regla, IEnumerable<ConsultaComputable> historial, int anio) =>
        historial
            .Where(consulta => consulta.FechaHora.Year == anio)
            .Where(consulta => MaquinaEstadosConsulta.ConsumeCupo(consulta.Estado))
            .Where(consulta => regla.Aplica(consulta.Especialidad, consulta.Modalidad))
            .Select(consulta => consulta.FechaHora)
            .ToList();
}
