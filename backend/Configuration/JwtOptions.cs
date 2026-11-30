using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ConsultasPlan.Configuration;

public sealed class JwtOptions : IValidatableObject
{
    public const string Seccion = "Jwt";
    private const int BytesMinimosClave = 32;

    [Required(AllowEmptyStrings = false)]
    public string Issuer { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Audience { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false, ErrorMessage = "Falta configurar Jwt:SigningKey (variable de entorno Jwt__SigningKey o user-secrets).")]
    public string SigningKey { get; init; } = string.Empty;

    [Range(5, 480)]
    public int ExpiracionMinutos { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Encoding.UTF8.GetByteCount(SigningKey) < BytesMinimosClave)
        {
            yield return new ValidationResult(
                $"Jwt:SigningKey debe tener al menos {BytesMinimosClave} bytes.",
                [nameof(SigningKey)]);
        }
    }
}
