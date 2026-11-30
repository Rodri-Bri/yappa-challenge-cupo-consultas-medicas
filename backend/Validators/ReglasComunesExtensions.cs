using System.Text.RegularExpressions;
using FluentValidation;

namespace ConsultasPlan.Validators;

public static class ReglasComunesExtensions
{
    private static readonly TimeSpan TiempoMaximoRegex = TimeSpan.FromMilliseconds(100);

    public static IRuleBuilderOptions<T, string> LargoRecortadoEntre<T>(this IRuleBuilder<T, string> regla, string campo, int minimo, int maximo) =>
        regla.Must(texto => texto is not null && texto.Trim().Length >= minimo && texto.Trim().Length <= maximo)
            .WithMessage(MensajesValidacion.LargoEntre(campo, minimo, maximo));

    public static IRuleBuilderOptions<T, string> CumplePatron<T>(this IRuleBuilder<T, string> regla, string patron, string mensaje) =>
        regla.Must(texto => texto is not null && Regex.IsMatch(texto.Trim(), patron, RegexOptions.None, TiempoMaximoRegex))
            .WithMessage(mensaje);

    public static IRuleBuilderOptions<T, string> SinCaracteresDeControl<T>(this IRuleBuilder<T, string> regla) =>
        regla.Must(texto => texto is null || !texto.Any(char.IsControl))
            .WithMessage(MensajesValidacion.TextoConCaracteresDeControl);

    public static IRuleBuilderOptions<T, int> IdentificadorValido<T>(this IRuleBuilder<T, int> regla) =>
        regla.GreaterThan(0).WithMessage(MensajesValidacion.IdentificadorInvalido);
}
