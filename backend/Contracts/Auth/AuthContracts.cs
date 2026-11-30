namespace ConsultasPlan.Contracts.Auth;

public sealed record LoginRequest(string NombreUsuario, string Password);

public sealed record LoginResponse(string Token, DateTime ExpiraEnUtc, string NombreUsuario, string Rol);
