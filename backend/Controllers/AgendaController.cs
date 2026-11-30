using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ConsultasPlan.Configuration;
using ConsultasPlan.Contracts.Agenda;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class AgendaController : ControllerBase
{
    private readonly AgendaOptions _agenda;

    public AgendaController(IOptions<AgendaOptions> agenda)
    {
        _agenda = agenda.Value;
    }

    [HttpGet("parametros")]
    [ProducesResponseType(typeof(ParametrosAgendaResponse), StatusCodes.Status200OK)]
    public IActionResult GetParametros()
    {
        return Ok(new ParametrosAgendaResponse(_agenda.ZonaHoraria, _agenda.HorasMinimasCancelacion, _agenda.DiasMaximosAnticipacion));
    }
}
