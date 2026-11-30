using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ConsultasPlan.Web;

public sealed class FiltroDeValidacion(IServiceProvider servicios) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var parametro in context.ActionDescriptor.Parameters.Where(p => p.BindingInfo?.BindingSource == BindingSource.Body))
        {
            if (!context.ActionArguments.TryGetValue(parametro.Name, out var argumento) || argumento is null)
            {
                context.ModelState.AddModelError(parametro.Name, MensajesHttp.CuerpoObligatorio);
                continue;
            }

            var tipoValidador = typeof(IValidator<>).MakeGenericType(argumento.GetType());
            if (servicios.GetService(tipoValidador) is not IValidator validador)
            {
                continue;
            }

            var resultado = await validador.ValidateAsync(
                new ValidationContext<object>(argumento), context.HttpContext.RequestAborted);
            foreach (var error in resultado.Errors)
            {
                context.ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!context.ModelState.IsValid)
        {
            context.Result = RespuestasDeValidacion.Crear(context);
            return;
        }

        await next();
    }
}

public static class RespuestasDeValidacion
{
    private const string PrefijoRutaJson = "$.";

    public static IActionResult Crear(ActionContext context)
    {
        var errores = context.ModelState
            .Where(entrada => entrada.Value is { Errors.Count: > 0 })
            .GroupBy(entrada => NormalizarClave(entrada.Key))
            .ToDictionary(
                grupo => grupo.Key,
                grupo => grupo
                    .SelectMany(entrada => entrada.Value!.Errors.Select(error => MensajeSeguro(entrada.Key, error)))
                    .Distinct()
                    .ToArray());

        var problema = new ValidationProblemDetails(errores)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = TitulosProblema.SolicitudInvalida,
            Detail = MensajesHttp.SolicitudInvalida,
            Extensions = { [ExtensionesProblema.Codigo] = CodigosHttp.SolicitudInvalida }
        };
        return new BadRequestObjectResult(problema) { ContentTypes = { FabricaProblemas.TipoContenido } };
    }

    private static string NormalizarClave(string clave)
    {
        var sinPrefijo = clave.StartsWith(PrefijoRutaJson, StringComparison.Ordinal) ? clave[PrefijoRutaJson.Length..] : clave;
        return string.Join('.', sinPrefijo.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
    }

    private static string MensajeSeguro(string clave, ModelError error) =>
        error.Exception is not null || clave.StartsWith('$') || string.IsNullOrWhiteSpace(error.ErrorMessage)
            ? MensajesHttp.FormatoInvalido
            : error.ErrorMessage;
}
