using ConsultasPlan.Models;
using ConsultasPlan.Models.Cupos;

namespace ConsultasPlan.Common;

public static class ErroresNegocio
{
    public static readonly ErrorNegocio AfiliadoNoEncontrado =
        new(CodigosError.AfiliadoNoEncontrado, "El afiliado no existe o fue dado de baja.", TipoError.NoEncontrado);

    public static readonly ErrorNegocio ConsultaNoEncontrada =
        new(CodigosError.ConsultaNoEncontrada, "La consulta no existe.", TipoError.NoEncontrado);

    public static readonly ErrorNegocio AfiliadoReferenciadoInexistente =
        new(CodigosError.AfiliadoReferenciadoInexistente, "El afiliado indicado en la solicitud no existe.", TipoError.ReglaDeNegocio);

    public static readonly ErrorNegocio AfiliadoDadoDeBaja =
        new(CodigosError.AfiliadoDadoDeBaja, "El afiliado fue dado de baja y no puede agendar consultas.", TipoError.ReglaDeNegocio);

    public static readonly ErrorNegocio AfiliadoBloqueado =
        new(CodigosError.AfiliadoBloqueado, "El afiliado se encuentra bloqueado para agendar consultas.", TipoError.ReglaDeNegocio);

    public static readonly ErrorNegocio ProfesionalReferenciadoInexistente =
        new(CodigosError.ProfesionalReferenciadoInexistente, "El profesional indicado en la solicitud no existe.", TipoError.ReglaDeNegocio);

    public static readonly ErrorNegocio DniDuplicado =
        new(CodigosError.DniDuplicado, "Ya existe un afiliado con ese DNI.", TipoError.Conflicto);

    public static readonly ErrorNegocio DniDeAfiliadoDadoDeBaja =
        new(CodigosError.DniDeAfiliadoDadoDeBaja, "El DNI corresponde a un afiliado dado de baja. Un administrador puede reactivarlo para conservar su historial.", TipoError.Conflicto);

    public static readonly ErrorNegocio AfiliadoYaActivo =
        new(CodigosError.AfiliadoYaActivo, "El afiliado ya se encuentra activo.", TipoError.Conflicto);

    public static readonly ErrorNegocio AfiliadoConConsultasActivas =
        new(CodigosError.AfiliadoConConsultasActivas, "El afiliado tiene consultas pendientes o confirmadas. Cancelalas antes de darlo de baja.", TipoError.Conflicto);

    public static readonly ErrorNegocio HorarioProfesionalOcupado =
        new(CodigosError.HorarioProfesionalOcupado, "El profesional ya tiene una consulta en ese horario.", TipoError.Conflicto);

    public static readonly ErrorNegocio HorarioAfiliadoOcupado =
        new(CodigosError.HorarioAfiliadoOcupado, "El afiliado ya tiene otra consulta en ese horario.", TipoError.Conflicto);

    public static readonly ErrorNegocio ModificacionConcurrente =
        new(CodigosError.ModificacionConcurrente, "Otro usuario modificó el registro al mismo tiempo. Actualizá la información y volvé a intentar.", TipoError.Conflicto);

    public static readonly ErrorNegocio DatosEnConflicto =
        new(CodigosError.DatosEnConflicto, "La operación entra en conflicto con datos existentes. Actualizá la información y volvé a intentar.", TipoError.Conflicto);

    public static readonly ErrorNegocio ConfirmacionDeConsultaPasada =
        new(CodigosError.ConfirmacionFueraDeTermino, "No se puede confirmar una consulta cuya fecha ya pasó.", TipoError.ReglaDeNegocio);

    public static readonly ErrorNegocio AtencionDeConsultaFutura =
        new(CodigosError.AtencionDeConsultaFutura, "No se puede registrar la atención de una consulta futura.", TipoError.ReglaDeNegocio);

    public static readonly ErrorNegocio AtencionFueraDelAnioEnCurso =
        new(CodigosError.AtencionFueraDelAnio, "Solo se pueden registrar atenciones de consultas del año en curso.", TipoError.ReglaDeNegocio);

    public static readonly ErrorNegocio InasistenciaDeConsultaFutura =
        new(CodigosError.InasistenciaDeConsultaFutura, "No se puede registrar una inasistencia sobre una consulta futura.", TipoError.ReglaDeNegocio);

    public static ErrorNegocio CancelacionFueraDePlazo(int horasMinimas) =>
        new(CodigosError.CancelacionFueraDePlazo, $"No se puede cancelar con menos de {horasMinimas} horas de anticipación.", TipoError.ReglaDeNegocio);

    public static ErrorNegocio TransicionInvalida(EstadoConsulta origen, EstadoConsulta destino) =>
        new(CodigosError.TransicionDeEstadoInvalida, $"Una consulta en estado {origen} no puede pasar a {destino}.", TipoError.ReglaDeNegocio);

    public static ErrorNegocio CupoAnualAgotado(ReglaCupo regla, int anio) =>
        new(CodigosError.CupoAnualAgotado,
            $"El afiliado ya utilizó las {regla.MaximoAnual} consultas de {regla.Especialidad} ({regla.Modalidad}) que incluye el plan para {anio}.",
            TipoError.ReglaDeNegocio);

    public static ErrorNegocio CupoMensualAgotado(ReglaCupo regla) =>
        new(CodigosError.CupoMensualAgotado,
            $"El plan incluye como máximo {regla.MaximoMensual} consulta(s) de {regla.Especialidad} ({regla.Modalidad}) por mes y el afiliado ya la utilizó en ese mes.",
            TipoError.ReglaDeNegocio);
}
