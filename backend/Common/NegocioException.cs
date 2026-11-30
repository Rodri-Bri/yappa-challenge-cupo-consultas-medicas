namespace ConsultasPlan.Common;

public sealed class NegocioException(ErrorNegocio error) : Exception(error.Mensaje)
{
    public ErrorNegocio Error { get; } = error;
}
