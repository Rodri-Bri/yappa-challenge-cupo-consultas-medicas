namespace ConsultasPlan.Common;

public static class CodigosError
{
    public const string AfiliadoNoEncontrado = "AFILIADO_NO_ENCONTRADO";
    public const string ConsultaNoEncontrada = "CONSULTA_NO_ENCONTRADA";
    public const string AfiliadoReferenciadoInexistente = "AFILIADO_REFERENCIADO_INEXISTENTE";
    public const string AfiliadoDadoDeBaja = "AFILIADO_DADO_DE_BAJA";
    public const string AfiliadoBloqueado = "AFILIADO_BLOQUEADO";
    public const string ProfesionalReferenciadoInexistente = "PROFESIONAL_REFERENCIADO_INEXISTENTE";
    public const string DniDuplicado = "DNI_DUPLICADO";
    public const string DniDeAfiliadoDadoDeBaja = "DNI_DE_AFILIADO_DADO_DE_BAJA";
    public const string AfiliadoYaActivo = "AFILIADO_YA_ACTIVO";
    public const string AfiliadoConConsultasActivas = "AFILIADO_CON_CONSULTAS_ACTIVAS";
    public const string HorarioProfesionalOcupado = "HORARIO_PROFESIONAL_OCUPADO";
    public const string HorarioAfiliadoOcupado = "HORARIO_AFILIADO_OCUPADO";
    public const string ModificacionConcurrente = "MODIFICACION_CONCURRENTE";
    public const string DatosEnConflicto = "DATOS_EN_CONFLICTO";
    public const string ConfirmacionFueraDeTermino = "CONFIRMACION_FUERA_DE_TERMINO";
    public const string AtencionDeConsultaFutura = "ATENCION_DE_CONSULTA_FUTURA";
    public const string AtencionFueraDelAnio = "ATENCION_FUERA_DEL_ANIO";
    public const string InasistenciaDeConsultaFutura = "INASISTENCIA_DE_CONSULTA_FUTURA";
    public const string CancelacionFueraDePlazo = "CANCELACION_FUERA_DE_PLAZO";
    public const string TransicionDeEstadoInvalida = "TRANSICION_DE_ESTADO_INVALIDA";
    public const string CupoAnualAgotado = "CUPO_ANUAL_AGOTADO";
    public const string CupoMensualAgotado = "CUPO_MENSUAL_AGOTADO";
}
