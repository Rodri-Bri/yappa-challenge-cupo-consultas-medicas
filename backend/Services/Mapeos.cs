using ConsultasPlan.Contracts.Afiliados;
using ConsultasPlan.Contracts.Catalogos;
using ConsultasPlan.Contracts.Consultas;
using ConsultasPlan.Contracts.Cupos;
using ConsultasPlan.Models;
using ConsultasPlan.Models.Cupos;

namespace ConsultasPlan.Services;

public static class Mapeos
{
    public static AfiliadoResponse ARespuesta(this Afiliado afiliado, IReadOnlyList<ResumenCupo> cupos) =>
        new(afiliado.Id,
            afiliado.NombreCompleto,
            afiliado.DNI,
            afiliado.Email,
            afiliado.Telefono,
            afiliado.Plan,
            afiliado.Bloqueado,
            afiliado.FechaBloqueo,
            afiliado.CreatedAt,
            cupos.Select(ResumenCupoResponse.Desde).ToList());

    public static ConsultaResponse ARespuesta(this Consulta consulta, IReadOnlyList<EstadoConsulta> transiciones) =>
        new(consulta.Id,
            consulta.AfiliadoId,
            consulta.Afiliado?.NombreCompleto,
            consulta.ProfesionalId,
            consulta.Profesional?.NombreCompleto,
            consulta.Profesional?.Especialidad,
            consulta.FechaHora,
            consulta.Modalidad,
            consulta.Estado,
            consulta.Motivo,
            transiciones);

    public static ConsultaDetalleResponse ADetalle(this Consulta consulta, IReadOnlyList<EstadoConsulta> transiciones) =>
        new(consulta.Id,
            consulta.AfiliadoId,
            consulta.Afiliado?.NombreCompleto,
            consulta.Afiliado?.DNI,
            consulta.ProfesionalId,
            consulta.Profesional?.NombreCompleto,
            consulta.Profesional?.Especialidad,
            consulta.Profesional?.Sede?.Nombre,
            consulta.FechaHora,
            consulta.Modalidad,
            consulta.Estado,
            consulta.Motivo,
            consulta.FechaCreacion,
            transiciones);

    public static SedeResponse ARespuesta(this Sede sede) => new(sede.Id, sede.Nombre, sede.Direccion);

    public static ProfesionalResponse ARespuesta(this Profesional profesional) =>
        new(profesional.Id, profesional.NombreCompleto, profesional.Especialidad, profesional.SedeId, profesional.Sede?.Nombre);
}
