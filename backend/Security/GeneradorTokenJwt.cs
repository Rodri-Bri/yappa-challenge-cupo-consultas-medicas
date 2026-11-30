using System.Globalization;
using System.Security.Claims;
using System.Text;
using ConsultasPlan.Configuration;
using ConsultasPlan.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ConsultasPlan.Security;

public sealed record TokenEmitido(string Token, DateTime ExpiraEnUtc);

public interface IGeneradorTokenJwt
{
    TokenEmitido Generar(Usuario usuario);
}

public sealed class GeneradorTokenJwt(IOptions<JwtOptions> opciones, TimeProvider reloj) : IGeneradorTokenJwt
{
    private readonly JsonWebTokenHandler _handler = new();

    public TokenEmitido Generar(Usuario usuario)
    {
        var configuracion = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var expiracion = ahora.AddMinutes(configuracion.ExpiracionMinutos);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = configuracion.Issuer,
            Audience = configuracion.Audience,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expiracion,
            SigningCredentials = CrearCredenciales(configuracion.SigningKey),
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(JwtRegisteredClaimNames.UniqueName, usuario.NombreUsuario),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimsJwt.Rol, usuario.Rol)
            ])
        };

        return new TokenEmitido(_handler.CreateToken(descriptor), expiracion);
    }

    public static SymmetricSecurityKey CrearClave(string signingKey) => new(Encoding.UTF8.GetBytes(signingKey));

    private static SigningCredentials CrearCredenciales(string signingKey) =>
        new(CrearClave(signingKey), SecurityAlgorithms.HmacSha256);
}

public static class ClaimsJwt
{
    public const string Rol = "role";
    public const string NombreUsuario = JwtRegisteredClaimNames.UniqueName;
}
