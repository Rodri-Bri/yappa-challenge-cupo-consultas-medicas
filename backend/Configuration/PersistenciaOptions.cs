using System.ComponentModel.DataAnnotations;

namespace ConsultasPlan.Configuration;

public sealed class PersistenciaOptions
{
    public const string Seccion = "Persistencia";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Falta configurar Persistencia:CadenaConexion.")]
    public string CadenaConexion { get; init; } = string.Empty;

    [Required(ErrorMessage = "Falta configurar Persistencia:CargarDatosDemo.")]
    public bool? CargarDatosDemo { get; init; }
}
