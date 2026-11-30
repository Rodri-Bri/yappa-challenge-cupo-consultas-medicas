using System.ComponentModel.DataAnnotations;

namespace ConsultasPlan.Configuration;

public sealed class CorsOptions : IValidatableObject
{
    public const string Seccion = "Cors";
    public const string NombrePolitica = "FrontendConsultas";

    [Required]
    [MinLength(1, ErrorMessage = "Falta configurar al menos un origen en Cors:OrigenesPermitidos.")]
    public string[] OrigenesPermitidos { get; init; } = [];

    [Range(1, 86400)]
    public int SegundosCachePreflight { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var origen in OrigenesPermitidos)
        {
            if (!EsOrigenValido(origen))
            {
                yield return new ValidationResult(
                    $"Cors:OrigenesPermitidos contiene un origen inválido: '{origen}'. Debe ser esquema://host[:puerto], sin comodines ni rutas.",
                    [nameof(OrigenesPermitidos)]);
            }
        }
    }

    private static bool EsOrigenValido(string origen) =>
        !origen.Contains('*')
        && Uri.TryCreate(origen, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.AbsolutePath == "/"
        && !origen.EndsWith('/')
        && string.IsNullOrEmpty(uri.Query);
}
