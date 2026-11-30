using ConsultasPlan.Common;

namespace ConsultasPlan.Models.Cupos;

public sealed record ReglaCupo(string Especialidad, ModalidadConsulta Modalidad, int MaximoAnual, int MaximoMensual)
{
    public bool Aplica(string especialidad, ModalidadConsulta modalidad) =>
        Modalidad == modalidad && TextoNormalizado.SonEquivalentes(Especialidad, especialidad);
}

public sealed record ConsultaComputable(DateTime FechaHora, EstadoConsulta Estado, ModalidadConsulta Modalidad, string Especialidad);

public sealed record ResumenCupo(
    string Especialidad,
    ModalidadConsulta Modalidad,
    int Anio,
    int MaximoAnual,
    int MaximoMensual,
    int Utilizadas,
    int Disponibles,
    IReadOnlyList<int> MesesUtilizados,
    IReadOnlyList<int> MesesCompletos);
