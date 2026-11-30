using ConsultasPlan.Contracts.Cupos;

namespace ConsultasPlan.Contracts.Afiliados;

public sealed record AfiliadoRequest(string NombreCompleto, string Dni, string Email, string Telefono);

public sealed record ReactivarAfiliadoRequest(string Dni);

public sealed record AfiliadoResponse(
    int Id,
    string NombreCompleto,
    string Dni,
    string Email,
    string Telefono,
    string Plan,
    bool Bloqueado,
    DateTime? FechaBloqueo,
    DateTime FechaAlta,
    IReadOnlyList<ResumenCupoResponse> CuposDelAnio);
