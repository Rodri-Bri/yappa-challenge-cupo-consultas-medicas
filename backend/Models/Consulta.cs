using ConsultasPlan.Common;

namespace ConsultasPlan.Models;

public class Consulta
{
    public int Id { get; set; }
    public int? AfiliadoId { get; set; }
    public Afiliado? Afiliado { get; set; }
    public int ProfesionalId { get; set; }
    public Profesional? Profesional { get; set; }
    public DateTime FechaHora { get; set; }
    public EstadoConsulta Estado { get; set; }
    public ModalidadConsulta Modalidad { get; set; }
    public DateTime FechaCreacion { get; set; }
    public string Motivo { get; set; } = string.Empty;

    public static Consulta Agendar(
        int afiliadoId, int profesionalId, DateTime fechaHora, ModalidadConsulta modalidad, string motivo, DateTime fechaCreacionUtc) =>
        new()
        {
            AfiliadoId = afiliadoId,
            ProfesionalId = profesionalId,
            FechaHora = fechaHora,
            Modalidad = modalidad,
            Motivo = motivo,
            Estado = EstadoConsulta.Pendiente,
            FechaCreacion = fechaCreacionUtc
        };

    public IReadOnlyList<EstadoConsulta> TransicionesPermitidas(DateTime ahora, ReglasAgenda reglas) =>
        Enum.GetValues<EstadoConsulta>()
            .Where(destino => ValidarTransicion(destino, ahora, reglas) is null)
            .ToList();

    public void CambiarEstado(EstadoConsulta destino, DateTime ahora, ReglasAgenda reglas)
    {
        var error = ValidarTransicion(destino, ahora, reglas);
        if (error is not null)
        {
            throw new NegocioException(error);
        }

        Estado = destino;
    }

    private ErrorNegocio? ValidarTransicion(EstadoConsulta destino, DateTime ahora, ReglasAgenda reglas)
    {
        if (!MaquinaEstadosConsulta.EsTransicionValida(Estado, destino))
        {
            return ErroresNegocio.TransicionInvalida(Estado, destino);
        }

        return destino switch
        {
            EstadoConsulta.Confirmado when FechaHora <= ahora => ErroresNegocio.ConfirmacionDeConsultaPasada,
            EstadoConsulta.Cancelado when FechaHora - ahora < reglas.AnticipacionMinimaCancelacion =>
                ErroresNegocio.CancelacionFueraDePlazo(reglas.HorasMinimasCancelacion),
            EstadoConsulta.Atendido when FechaHora > ahora => ErroresNegocio.AtencionDeConsultaFutura,
            EstadoConsulta.Atendido when FechaHora.Year != ahora.Year => ErroresNegocio.AtencionFueraDelAnioEnCurso,
            EstadoConsulta.Inasistencia when FechaHora > ahora => ErroresNegocio.InasistenciaDeConsultaFutura,
            _ => null
        };
    }
}
