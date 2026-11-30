using Microsoft.AspNetCore.Mvc;
using ConsultasPlan.Contracts.Catalogos;
using ConsultasPlan.Services;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class ProfesionalesController : ControllerBase
{
    private readonly ICatalogoService _catalogo;

    public ProfesionalesController(ICatalogoService catalogo)
    {
        _catalogo = catalogo;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProfesionalResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return Ok(await _catalogo.ListarProfesionalesAsync(ct));
    }
}
