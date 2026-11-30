using System.ComponentModel.DataAnnotations;
using ConsultasPlan.Security;

namespace ConsultasPlan.Configuration;

public sealed class UsuariosInicialesOptions : IValidatableObject
{
    public const string Seccion = "UsuariosIniciales";

    public List<UsuarioInicialOptions> Usuarios { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        for (var indice = 0; indice < Usuarios.Count; indice++)
        {
            foreach (var error in OpcionesExtensions.ValidarObjeto(Usuarios[indice], $"{Seccion}:Usuarios:{indice}"))
            {
                yield return error;
            }
        }

        var repetidos = Usuarios
            .GroupBy(usuario => usuario.NombreUsuario, StringComparer.OrdinalIgnoreCase)
            .Where(grupo => grupo.Count() > 1)
            .Select(grupo => grupo.Key);
        foreach (var repetido in repetidos)
        {
            yield return new ValidationResult($"{Seccion}: el usuario '{repetido}' está repetido.");
        }
    }
}

public sealed class UsuarioInicialOptions
{
    [Required(AllowEmptyStrings = false)]
    [RegularExpression(ReglasCredenciales.PatronNombreUsuario)]
    public string NombreUsuario { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    [MinLength(ReglasCredenciales.LargoMinimoPassword)]
    [MaxLength(ReglasCredenciales.LargoMaximoPassword)]
    public string Password { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    [AllowedValues(Roles.Administrador, Roles.Operador)]
    public string Rol { get; init; } = string.Empty;
}
