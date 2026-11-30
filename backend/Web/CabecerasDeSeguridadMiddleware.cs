namespace ConsultasPlan.Web;

public sealed class CabecerasDeSeguridadMiddleware(RequestDelegate next)
{
    private const string PrefijoSwagger = "/swagger";
    private const string PoliticaContenidoApi = "default-src 'none'; frame-ancestors 'none'";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var cabeceras = context.Response.Headers;
            cabeceras.XContentTypeOptions = "nosniff";
            cabeceras.XFrameOptions = "DENY";
            cabeceras["Referrer-Policy"] = "no-referrer";
            cabeceras["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            cabeceras["Cross-Origin-Opener-Policy"] = "same-origin";

            if (!context.Request.Path.StartsWithSegments(PrefijoSwagger))
            {
                cabeceras.ContentSecurityPolicy = PoliticaContenidoApi;
                cabeceras.CacheControl = "no-store";
                cabeceras.Pragma = "no-cache";
            }

            return Task.CompletedTask;
        });

        return next(context);
    }
}
