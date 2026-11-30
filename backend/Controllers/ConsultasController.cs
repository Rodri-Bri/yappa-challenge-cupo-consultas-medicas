using Microsoft.AspNetCore.Mvc;
using ConsultasPlan.Contracts.Consultas;
using ConsultasPlan.Models;
using ConsultasPlan.Services;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class ConsultasController : ControllerBase
{
    private readonly IConsultaService _consultas;

    public ConsultasController(IConsultaService consultas)
    {
        _consultas = consultas;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ConsultaResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return Ok(await _consultas.ListarAsync(ct));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ConsultaDetalleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        return Ok(await _consultas.ObtenerAsync(id, ct));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ConsultaDetalleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CrearConsulta([FromBody] CrearConsultaRequest request, CancellationToken ct)
    {
        var consulta = await _consultas.CrearAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = consulta.Id }, consulta);
    }

    [HttpPost("{id:int}/cancelacion")]
    [ProducesResponseType(typeof(ConsultaDetalleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CancelarConsulta(int id, CancellationToken ct)
    {
        return Ok(await _consultas.CambiarEstadoAsync(id, EstadoConsulta.Cancelado, ct));
    }

    [HttpPost("{id:int}/inasistencia")]
    [ProducesResponseType(typeof(ConsultaDetalleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> MarcarInasistencia(int id, CancellationToken ct)
    {
        return Ok(await _consultas.CambiarEstadoAsync(id, EstadoConsulta.Inasistencia, ct));
    }

    [HttpPost("{id:int}/atencion")]
    [ProducesResponseType(typeof(ConsultaDetalleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RegistrarAtencion(int id, CancellationToken ct)
    {
        return Ok(await _consultas.CambiarEstadoAsync(id, EstadoConsulta.Atendido, ct));
    }

    [HttpPut("{id:int}/estado")]
    [ProducesResponseType(typeof(ConsultaDetalleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ActualizarEstado(int id, [FromBody] ActualizarEstadoRequest request, CancellationToken ct)
    {
        return Ok(await _consultas.CambiarEstadoAsync(id, request.Estado!.Value, ct));
    }
}
