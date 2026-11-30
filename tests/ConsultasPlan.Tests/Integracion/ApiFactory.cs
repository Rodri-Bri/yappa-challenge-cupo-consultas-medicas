using System.Net.Http.Headers;
using System.Net.Http.Json;
using ConsultasPlan.Contracts.Auth;
using ConsultasPlan.Tests.Soporte;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConsultasPlan.Tests.Integracion;

public class ApiFactory : WebApplicationFactory<Program>
{
    public const string OrigenPermitido = "http://localhost:5173";
    public const string UsuarioAdministrador = "admin.pruebas";
    public const string UsuarioOperador = "operador.pruebas";
    public const string Password = "Clave-De-Pruebas-2026";
    public const string ClaveDeFirma = "clave-de-firma-exclusiva-para-pruebas-automatizadas-0123456789";
    public const string Emisor = "consultas-plan-api";
    public const string Audiencia = "consultas-plan-web";

    private readonly string _archivoBase = Path.Combine(Path.GetTempPath(), $"consultas-pruebas-{Guid.NewGuid():N}.db");

    public static Dictionary<string, string?> ConfiguracionValida(string archivoBase) => new()
    {
        ["AllowedHosts"] = "localhost",
        ["Persistencia:CadenaConexion"] = $"Data Source={archivoBase};Pooling=False",
        ["Persistencia:CargarDatosDemo"] = "true",
        ["Jwt:SigningKey"] = ClaveDeFirma,
        ["Cors:OrigenesPermitidos:0"] = OrigenPermitido,
        ["UsuariosIniciales:Usuarios:0:NombreUsuario"] = UsuarioAdministrador,
        ["UsuariosIniciales:Usuarios:0:Password"] = Password,
        ["UsuariosIniciales:Usuarios:0:Rol"] = "Administrador",
        ["UsuariosIniciales:Usuarios:1:NombreUsuario"] = UsuarioOperador,
        ["UsuariosIniciales:Usuarios:1:Password"] = Password,
        ["UsuariosIniciales:Usuarios:1:Rol"] = "Operador",
        ["LimiteLogin:IntentosPorVentana"] = "100"
    };

    protected virtual IReadOnlyDictionary<string, string?> AjustesDeConfiguracion() => new Dictionary<string, string?>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        var configuracion = ConfiguracionValida(_archivoBase);
        foreach (var (clave, valor) in AjustesDeConfiguracion())
        {
            configuracion[clave] = valor;
        }

        foreach (var (clave, valor) in configuracion)
        {
            builder.UseSetting(clave, valor);
        }

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Fechas.Reloj());
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.TokenValidationParameters.LifetimeValidator = (emitido, expira, _, parametros) =>
                    expira > Fechas.AhoraUtc.UtcDateTime.Subtract(parametros.ClockSkew)
                    && (emitido is null || emitido <= Fechas.AhoraUtc.UtcDateTime.Add(parametros.ClockSkew)));
        });
    }

    public async Task<HttpClient> ClienteAutenticadoAsync(string usuario = UsuarioAdministrador)
    {
        var cliente = CreateClient();
        var respuesta = await cliente.PostAsJsonAsync("/auth/login", new LoginRequest(usuario, Password));
        respuesta.EnsureSuccessStatusCode();
        var sesion = await respuesta.Content.ReadFromJsonAsync<LoginResponse>(Json.Opciones);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.Token);
        return cliente;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        foreach (var archivo in Directory.GetFiles(Path.GetTempPath(), $"{Path.GetFileName(_archivoBase)}*"))
        {
            File.Delete(archivo);
        }
    }
}
