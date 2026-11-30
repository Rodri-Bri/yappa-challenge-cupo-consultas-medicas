using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ConsultasPlan.Contracts.Afiliados;
using ConsultasPlan.Contracts.Cupos;
using ConsultasPlan.Security;
using ConsultasPlan.Services;
using ConsultasPlan.Validators;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class AfiliadosController : ControllerBase
{
    private readonly IAfiliadoService _afiliados;

    public AfiliadosController(IAfiliadoService afiliados)
    {
        _afiliados = afiliados;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AfiliadoResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return Ok(await _afiliados.ListarAsync(ct));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AfiliadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        return Ok(await _afiliados.ObtenerAsync(id, ct));
    }

    [HttpGet("{id:int}/cupos")]
    [ProducesResponseType(typeof(IReadOnlyList<ResumenCupoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCupos(
        int id,
        [FromQuery, Range(ReglasDeCampos.AnioMinimoConsulta, ReglasDeCampos.AnioMaximoConsulta, ErrorMessage = MensajesValidacion.AnioFueraDeRango)] int? anio,
        CancellationToken ct)
    {
        return Ok(await _afiliados.ObtenerCuposAsync(id, anio, ct));
    }

    [HttpPost]
    [ProducesResponseType(typeof(AfiliadoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] AfiliadoRequest request, CancellationToken ct)
    {
        var afiliado = await _afiliados.CrearAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = afiliado.Id }, afiliado);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(AfiliadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] AfiliadoRequest request, CancellationToken ct)
    {
        return Ok(await _afiliados.ActualizarAsync(id, request, ct));
    }

    [HttpPost("reactivacion")]
    [Authorize(Policy = PoliticasAutorizacion.SoloAdministrador)]
    [ProducesResponseType(typeof(AfiliadoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reactivar([FromBody] ReactivarAfiliadoRequest request, CancellationToken ct)
    {
        return Ok(await _afiliados.ReactivarAsync(request, ct));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PoliticasAutorizacion.SoloAdministrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _afiliados.DarDeBajaAsync(id, ct);
        return NoContent();
    }
}
