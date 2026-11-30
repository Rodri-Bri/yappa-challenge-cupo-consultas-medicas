using System.ComponentModel.DataAnnotations;
using ConsultasPlan.Models;

namespace ConsultasPlan.Configuration;

public sealed class AgendaOptions : IValidatableObject
{
    public const string Seccion = "Agenda";

    [Required(AllowEmptyStrings = false)]
    public string ZonaHoraria { get; init; } = string.Empty;

    [Range(1, 168)]
    public int HorasMinimasCancelacion { get; init; }

    [Range(1, 730)]
    public int DiasMaximosAnticipacion { get; init; }

    public ReglasAgenda Reglas => new(HorasMinimasCancelacion);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(ZonaHoraria, out _))
        {
            yield return new ValidationResult(
                $"Agenda:ZonaHoraria '{ZonaHoraria}' no es una zona horaria válida.",
                [nameof(ZonaHoraria)]);
        }
    }
}
