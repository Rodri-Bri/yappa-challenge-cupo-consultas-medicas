using Microsoft.AspNetCore.Mvc;

namespace ConsultasPlan.Web;

public static class FabricaProblemas
{
    public const string TipoContenido = "application/problem+json";

    public static ProblemDetails Crear(int status, string titulo, string detalle, string codigo) =>
        new()
        {
            Status = status,
            Title = titulo,
            Detail = detalle,
            Extensions = { [ExtensionesProblema.Codigo] = codigo }
        };

    public static ObjectResult Resultado(int status, string titulo, string detalle, string codigo) =>
        new(Crear(status, titulo, detalle, codigo)) { StatusCode = status, ContentTypes = { TipoContenido } };

    public static Task EscribirAsync(HttpContext contexto, int status, string titulo, string detalle, string codigo)
    {
        contexto.Response.StatusCode = status;
        var problemDetails = contexto.RequestServices.GetRequiredService<IProblemDetailsService>();
        return problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = Crear(status, titulo, detalle, codigo)
        }).AsTask();
    }
}
