using ConsultasPlan.Models;

namespace ConsultasPlan.Contracts.Consultas;

public sealed record CrearConsultaRequest(
    int AfiliadoId,
    int ProfesionalId,
    ModalidadConsulta? Modalidad,
    DateTime? FechaHora,
    string Motivo);

public sealed record ActualizarEstadoRequest(EstadoConsulta? Estado);

public sealed record ConsultaResponse(
    int Id,
    int? AfiliadoId,
    string? AfiliadoNombre,
    int ProfesionalId,
    string? ProfesionalNombre,
    string? Especialidad,
    DateTime FechaHora,
    ModalidadConsulta Modalidad,
    EstadoConsulta Estado,
    string Motivo,
    IReadOnlyList<EstadoConsulta> TransicionesPermitidas);

public sealed record ConsultaDetalleResponse(
    int Id,
    int? AfiliadoId,
    string? AfiliadoNombre,
    string? AfiliadoDni,
    int ProfesionalId,
    string? ProfesionalNombre,
    string? Especialidad,
    string? Sede,
    DateTime FechaHora,
    ModalidadConsulta Modalidad,
    EstadoConsulta Estado,
    string Motivo,
    DateTime FechaCreacion,
    IReadOnlyList<EstadoConsulta> TransicionesPermitidas);
