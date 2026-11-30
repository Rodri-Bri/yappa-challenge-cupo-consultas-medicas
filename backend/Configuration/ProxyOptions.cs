using System.ComponentModel.DataAnnotations;
using System.Net;

namespace ConsultasPlan.Configuration;

public sealed class ProxyOptions : IValidatableObject
{
    public const string Seccion = "Proxy";

    public string[] ProxiesConocidos { get; init; } = [];

    public IEnumerable<IPAddress> Direcciones => ProxiesConocidos.Select(IPAddress.Parse);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var proxy in ProxiesConocidos.Where(proxy => !IPAddress.TryParse(proxy, out _)))
        {
            yield return new ValidationResult(
                $"Proxy:ProxiesConocidos contiene una dirección IP inválida: '{proxy}'.",
                [nameof(ProxiesConocidos)]);
        }
    }
}
