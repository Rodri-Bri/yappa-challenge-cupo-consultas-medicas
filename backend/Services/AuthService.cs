using ConsultasPlan.Contracts.Auth;
using ConsultasPlan.Data;
using ConsultasPlan.Logging;
using ConsultasPlan.Models;
using ConsultasPlan.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public enum EstadoLogin
{
    Exitoso,
    CredencialesInvalidas,
    UsuarioBloqueado
}

public sealed record ResultadoLogin(EstadoLogin Estado, LoginResponse? Sesion = null);

public interface IAuthService
{
    Task<ResultadoLogin> IniciarSesionAsync(LoginRequest request, CancellationToken ct);
}

public sealed class AuthService(
    AppDbContext db,
    IPasswordHasher<Usuario> hasher,
    IGeneradorTokenJwt generadorToken,
    IControlIntentosLogin controlIntentos,
    ILogger<AuthService> logger) : IAuthService
{
    private static readonly Usuario UsuarioFicticio = new() { PasswordHash = new PasswordHasher<Usuario>().HashPassword(new Usuario(), Guid.NewGuid().ToString()) };

    public async Task<ResultadoLogin> IniciarSesionAsync(LoginRequest request, CancellationToken ct)
    {
        var nombreUsuario = request.NombreUsuario.Trim();
        if (controlIntentos.EstaBloqueado(nombreUsuario))
        {
            Log.LoginBloqueado(logger);
            return new ResultadoLogin(EstadoLogin.UsuarioBloqueado);
        }

        var usuario = await db.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario && u.Activo, ct);

        var candidato = usuario ?? UsuarioFicticio;
        var resultado = hasher.VerifyHashedPassword(candidato, candidato.PasswordHash, request.Password);

        if (usuario is null || resultado == PasswordVerificationResult.Failed)
        {
            controlIntentos.RegistrarFallo(nombreUsuario);
            Log.LoginFallido(logger);
            return new ResultadoLogin(EstadoLogin.CredencialesInvalidas);
        }

        controlIntentos.Reiniciar(nombreUsuario);
        var token = generadorToken.Generar(usuario);
        Log.LoginExitoso(logger, usuario.Id);
        return new ResultadoLogin(EstadoLogin.Exitoso,
            new LoginResponse(token.Token, token.ExpiraEnUtc, usuario.NombreUsuario, usuario.Rol));
    }
}
