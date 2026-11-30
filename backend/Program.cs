using ConsultasPlan.Configuration;
using ConsultasPlan.Data;
using ConsultasPlan.Web;

var builder = WebApplication.CreateBuilder(args);

HostsPermitidos.Validar(builder.Configuration, builder.Environment);

var limites = builder.Configuration.ObtenerOpcionesValidadas<LimitesApiOptions>(LimitesApiOptions.Seccion);
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = limites.TamanioMaximoCuerpoBytes;
});

builder.Services
    .AgregarOpciones(builder.Configuration)
    .AgregarPersistencia(builder.Configuration)
    .AgregarServiciosDeNegocio()
    .AgregarSeguridad(builder.Configuration, builder.Environment)
    .AgregarCors(builder.Configuration)
    .AgregarLimiteDeSolicitudes(builder.Configuration)
    .AgregarSoporteDeProxy(builder.Configuration)
    .AgregarApi()
    .AgregarDocumentacionApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<InicializadorBaseDeDatos>().InicializarAsync(app.Lifetime.ApplicationStopping);
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseMiddleware<CabecerasDeSeguridadMiddleware>();
app.UseCors(CorsOptions.NombrePolitica);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks(RutasApi.Salud).AllowAnonymous().DisableRateLimiting();

app.Run();

public partial class Program;
