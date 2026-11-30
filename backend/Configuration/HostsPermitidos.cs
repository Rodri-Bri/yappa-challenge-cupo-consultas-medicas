namespace ConsultasPlan.Configuration;

public static class HostsPermitidos
{
    public const string Clave = "AllowedHosts";
    private const string Comodin = "*";

    public static void Validar(IConfiguration configuration, IHostEnvironment entorno)
    {
        var valor = configuration[Clave];
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new InvalidOperationException(
                $"Falta configurar {Clave} con los hosts permitidos separados por ';' (variable de entorno {Clave}).");
        }

        if (!entorno.IsDevelopment() && valor.Split(';').Any(host => host.Trim() == Comodin))
        {
            throw new InvalidOperationException($"{Clave} no puede ser '{Comodin}' fuera de Development.");
        }
    }
}
