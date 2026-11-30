using ConsultasPlan.Models;
using ConsultasPlan.Models.Cupos;

namespace ConsultasPlan.Contracts.Cupos;

public sealed record ResumenCupoResponse(
    string Especialidad,
    ModalidadConsulta Modalidad,
    int Anio,
    int MaximoAnual,
    int MaximoMensual,
    int Utilizadas,
    int Disponibles,
    IReadOnlyList<int> MesesUtilizados,
    IReadOnlyList<int> MesesCompletos)
{
    public static ResumenCupoResponse Desde(ResumenCupo resumen) =>
        new(resumen.Especialidad, resumen.Modalidad, resumen.Anio, resumen.MaximoAnual, resumen.MaximoMensual,
            resumen.Utilizadas, resumen.Disponibles, resumen.MesesUtilizados, resumen.MesesCompletos);
}
