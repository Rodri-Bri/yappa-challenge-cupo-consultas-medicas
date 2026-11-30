using System.ComponentModel.DataAnnotations;
using ConsultasPlan.Models;
using ConsultasPlan.Models.Cupos;

namespace ConsultasPlan.Configuration;

public sealed class CupoConsultasOptions : IValidatableObject
{
    public const string Seccion = "CupoConsultas";

    [Required]
    [MinLength(1, ErrorMessage = "Falta configurar al menos una regla en CupoConsultas:Reglas.")]
    public List<ReglaCupoOptions> Reglas { get; init; } = [];

    public IReadOnlyList<ReglaCupo> ReglasDeDominio =>
        Reglas.Select(regla => new ReglaCupo(regla.Especialidad, regla.Modalidad!.Value, regla.MaximoAnual, regla.MaximoMensual)).ToList();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        for (var indice = 0; indice < Reglas.Count; indice++)
        {
            var prefijo = $"{Seccion}:Reglas:{indice}";
            foreach (var error in OpcionesExtensions.ValidarObjeto(Reglas[indice], prefijo))
            {
                yield return error;
            }

            if (Reglas[indice].MaximoMensual > Reglas[indice].MaximoAnual)
            {
                yield return new ValidationResult($"{prefijo}: MaximoMensual no puede superar a MaximoAnual.");
            }
        }
    }
}

public sealed class ReglaCupoOptions
{
    [Required(AllowEmptyStrings = false)]
    public string Especialidad { get; init; } = string.Empty;

    [Required]
    [EnumDataType(typeof(ModalidadConsulta))]
    public ModalidadConsulta? Modalidad { get; init; }

    [Range(1, 366)]
    public int MaximoAnual { get; init; }

    [Range(1, 31)]
    public int MaximoMensual { get; init; }
}
