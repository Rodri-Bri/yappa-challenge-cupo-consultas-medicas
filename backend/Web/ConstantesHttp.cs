namespace ConsultasPlan.Web;

public static class RutasApi
{
    public const string Salud = "/health";
}

public static class TitulosProblema
{
    public const string NoEncontrado = "Recurso no encontrado";
    public const string Conflicto = "Conflicto";
    public const string ReglaDeNegocio = "Operación no permitida";
    public const string SolicitudInvalida = "Solicitud inválida";
    public const string ErrorInterno = "Error interno";
    public const string NoAutenticado = "No autenticado";
    public const string SinPermisos = "Sin permisos";
    public const string DemasiadasSolicitudes = "Demasiadas solicitudes";
}

public static class MensajesHttp
{
    public const string SolicitudInvalida = "La solicitud tiene errores de validación.";
    public const string SolicitudRechazada = "La solicitud no pudo procesarse: revisá el formato y el tamaño del contenido.";
    public const string CuerpoObligatorio = "El cuerpo de la solicitud es obligatorio.";
    public const string FormatoInvalido = "El valor enviado tiene un formato inválido o un campo no admitido.";
    public const string ErrorInterno = "Ocurrió un error inesperado. Si persiste, informá el identificador de traza.";
    public const string CredencialesInvalidas = "Usuario o contraseña incorrectos.";
    public const string NoAutenticado = "Tenés que iniciar sesión para acceder a este recurso.";
    public const string SinPermisos = "No tenés permisos para realizar esta operación.";
    public const string DemasiadasSolicitudes = "Superaste la cantidad de intentos permitidos. Esperá un momento y volvé a intentar.";
    public const string UsuarioBloqueado = "Demasiados intentos fallidos para este usuario. Esperá unos minutos y volvé a intentar.";
}

public static class CodigosHttp
{
    public const string SolicitudInvalida = "SOLICITUD_INVALIDA";
    public const string ErrorInterno = "ERROR_INTERNO";
    public const string CredencialesInvalidas = "CREDENCIALES_INVALIDAS";
    public const string NoAutenticado = "NO_AUTENTICADO";
    public const string SinPermisos = "SIN_PERMISOS";
    public const string DemasiadasSolicitudes = "DEMASIADAS_SOLICITUDES";
}

public static class ExtensionesProblema
{
    public const string Codigo = "codigo";
    public const string TraceId = "traceId";
}
