namespace ConsultasPlan.Contracts.Catalogos;

public sealed record SedeResponse(int Id, string Nombre, string Direccion);

public sealed record ProfesionalResponse(int Id, string NombreCompleto, string Especialidad, int SedeId, string? Sede);
