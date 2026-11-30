namespace ConsultasPlan.Logging;

public static partial class Log
{
    [LoggerMessage(EventId = 1000, Level = LogLevel.Information, Message = "Consulta {ConsultaId} creada para el afiliado {AfiliadoId}")]
    public static partial void ConsultaCreada(ILogger logger, int consultaId, int afiliadoId);

    [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "Consulta {ConsultaId} pasó de {EstadoAnterior} a {EstadoNuevo}")]
    public static partial void EstadoConsultaActualizado(ILogger logger, int consultaId, string estadoAnterior, string estadoNuevo);

    [LoggerMessage(EventId = 1100, Level = LogLevel.Information, Message = "Afiliado {AfiliadoId} creado")]
    public static partial void AfiliadoCreado(ILogger logger, int afiliadoId);

    [LoggerMessage(EventId = 1101, Level = LogLevel.Information, Message = "Afiliado {AfiliadoId} actualizado")]
    public static partial void AfiliadoActualizado(ILogger logger, int afiliadoId);

    [LoggerMessage(EventId = 1102, Level = LogLevel.Information, Message = "Afiliado {AfiliadoId} dado de baja")]
    public static partial void AfiliadoDadoDeBaja(ILogger logger, int afiliadoId);

    [LoggerMessage(EventId = 1103, Level = LogLevel.Information, Message = "Afiliado {AfiliadoId} reactivado")]
    public static partial void AfiliadoReactivado(ILogger logger, int afiliadoId);

    [LoggerMessage(EventId = 1200, Level = LogLevel.Information, Message = "Inicio de sesión exitoso del usuario {UsuarioId}")]
    public static partial void LoginExitoso(ILogger logger, int usuarioId);

    [LoggerMessage(EventId = 1201, Level = LogLevel.Warning, Message = "Intento de inicio de sesión fallido")]
    public static partial void LoginFallido(ILogger logger);

    [LoggerMessage(EventId = 1202, Level = LogLevel.Warning, Message = "Intento de inicio de sesión sobre un usuario bloqueado temporalmente")]
    public static partial void LoginBloqueado(ILogger logger);

    [LoggerMessage(EventId = 1300, Level = LogLevel.Information, Message = "Base de datos existente sin historial de migraciones: se registra la migración base {Migracion}")]
    public static partial void BaseLegadaRegistrada(ILogger logger, string migracion);

    [LoggerMessage(EventId = 1301, Level = LogLevel.Information, Message = "Se crearon {Cantidad} usuarios iniciales")]
    public static partial void UsuariosInicialesCreados(ILogger logger, int cantidad);

    [LoggerMessage(EventId = 1302, Level = LogLevel.Information, Message = "Datos de demostración cargados")]
    public static partial void DatosDemoCargados(ILogger logger);

    [LoggerMessage(EventId = 1400, Level = LogLevel.Information, Message = "Regla de negocio rechazada: {CodigoError} (traza {TraceId})")]
    public static partial void ReglaDeNegocioRechazada(ILogger logger, string codigoError, string traceId);

    [LoggerMessage(EventId = 1401, Level = LogLevel.Warning, Message = "Conflicto al guardar: {CodigoError} (traza {TraceId})")]
    public static partial void ConflictoDeIntegridad(ILogger logger, string codigoError, string traceId);

    [LoggerMessage(EventId = 1403, Level = LogLevel.Information, Message = "Solicitud cancelada por el cliente (traza {TraceId})")]
    public static partial void SolicitudCanceladaPorCliente(ILogger logger, string traceId);

    [LoggerMessage(EventId = 1402, Level = LogLevel.Error, Message = "Error no controlado (traza {TraceId})")]
    public static partial void ErrorNoControlado(ILogger logger, Exception exception, string traceId);
}
