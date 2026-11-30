using System.Collections.Frozen;

namespace ConsultasPlan.Models;

public static class MaquinaEstadosConsulta
{
    private static readonly FrozenDictionary<EstadoConsulta, EstadoConsulta[]> Transiciones =
        new Dictionary<EstadoConsulta, EstadoConsulta[]>
        {
            [EstadoConsulta.Pendiente] = [EstadoConsulta.Confirmado, EstadoConsulta.Cancelado, EstadoConsulta.Atendido, EstadoConsulta.Inasistencia],
            [EstadoConsulta.Confirmado] = [EstadoConsulta.Cancelado, EstadoConsulta.Atendido, EstadoConsulta.Inasistencia],
            [EstadoConsulta.Cancelado] = [],
            [EstadoConsulta.Atendido] = [],
            [EstadoConsulta.Inasistencia] = []
        }.ToFrozenDictionary();

    public static readonly IReadOnlyList<EstadoConsulta> EstadosActivos = [EstadoConsulta.Pendiente, EstadoConsulta.Confirmado];

    public static bool EsTransicionValida(EstadoConsulta origen, EstadoConsulta destino) =>
        Transiciones.TryGetValue(origen, out var destinos) && destinos.Contains(destino);

    public static bool ConsumeCupo(EstadoConsulta estado) => estado != EstadoConsulta.Cancelado;
}
