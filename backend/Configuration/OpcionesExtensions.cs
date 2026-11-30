using System.ComponentModel.DataAnnotations;

namespace ConsultasPlan.Configuration;

public static class OpcionesExtensions
{
    public static IServiceCollection AgregarOpcionesValidadas<TOpciones>(
        this IServiceCollection services, IConfiguration configuration, string seccion)
        where TOpciones : class
    {
        services.AddOptions<TOpciones>()
            .Bind(configuration.GetSection(seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }

    public static TOpciones ObtenerOpcionesValidadas<TOpciones>(this IConfiguration configuration, string seccion)
        where TOpciones : class, new()
    {
        var opciones = configuration.GetSection(seccion).Get<TOpciones>() ?? new TOpciones();
        var errores = ValidarObjeto(opciones, seccion).ToList();
        if (errores.Count > 0)
        {
            throw new InvalidOperationException(
                $"Configuración inválida en la sección '{seccion}': {string.Join(" | ", errores.Select(e => e.ErrorMessage))}");
        }

        return opciones;
    }

    public static IEnumerable<ValidationResult> ValidarObjeto(object instancia, string prefijo)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(instancia, new ValidationContext(instancia), resultados, validateAllProperties: true);
        return resultados.Select(resultado => new ValidationResult(
            $"{prefijo}: {resultado.ErrorMessage}",
            resultado.MemberNames.Select(miembro => $"{prefijo}:{miembro}")));
    }
}
