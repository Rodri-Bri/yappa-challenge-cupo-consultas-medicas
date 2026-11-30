using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ConsultasPlan.Configuration;
using ConsultasPlan.Contracts.Auth;
using ConsultasPlan.Services;
using ConsultasPlan.Web;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(LimiteLoginOptions.NombrePolitica)]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var resultado = await _auth.IniciarSesionAsync(request, ct);
        return resultado.Estado switch
        {
            EstadoLogin.Exitoso => Ok(resultado.Sesion),
            EstadoLogin.UsuarioBloqueado => FabricaProblemas.Resultado(StatusCodes.Status429TooManyRequests,
                TitulosProblema.DemasiadasSolicitudes, MensajesHttp.UsuarioBloqueado, CodigosHttp.DemasiadasSolicitudes),
            _ => FabricaProblemas.Resultado(StatusCodes.Status401Unauthorized, TitulosProblema.NoAutenticado,
                MensajesHttp.CredencialesInvalidas, CodigosHttp.CredencialesInvalidas)
        };
    }
}
