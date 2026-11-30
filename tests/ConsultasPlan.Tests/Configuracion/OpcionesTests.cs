using ConsultasPlan.Configuration;
using Microsoft.Extensions.Configuration;

namespace ConsultasPlan.Tests.Configuracion;

public class OpcionesTests
{
    private static IConfiguration Configuracion(Dictionary<string, string?> valores) =>
        new ConfigurationBuilder().AddInMemoryCollection(valores).Build();

    private static Action Obtener<T>(Dictionary<string, string?> valores, string seccion) where T : class, new() =>
        () => Configuracion(valores).ObtenerOpcionesValidadas<T>(seccion);

    [Fact]
    public void Falla_si_falta_la_clave_de_firma_jwt()
    {
        Obtener<JwtOptions>(new()
        {
            ["Jwt:Issuer"] = "api",
            ["Jwt:Audience"] = "web",
            ["Jwt:ExpiracionMinutos"] = "60"
        }, JwtOptions.Seccion).Should().Throw<InvalidOperationException>().WithMessage("*Jwt:SigningKey*");
    }

    [Fact]
    public void Falla_si_la_clave_de_firma_jwt_es_corta()
    {
        Obtener<JwtOptions>(new()
        {
            ["Jwt:Issuer"] = "api",
            ["Jwt:Audience"] = "web",
            ["Jwt:SigningKey"] = "corta",
            ["Jwt:ExpiracionMinutos"] = "60"
        }, JwtOptions.Seccion).Should().Throw<InvalidOperationException>().WithMessage("*32 bytes*");
    }

    [Fact]
    public void Falla_si_falta_la_expiracion_del_token()
    {
        Obtener<JwtOptions>(new()
        {
            ["Jwt:Issuer"] = "api",
            ["Jwt:Audience"] = "web",
            ["Jwt:SigningKey"] = new string('k', 64)
        }, JwtOptions.Seccion).Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("*")]
    [InlineData("http://*.ejemplo.com")]
    [InlineData("http://localhost:5173/")]
    [InlineData("http://localhost:5173/ruta")]
    [InlineData("ftp://localhost")]
    [InlineData("localhost:5173")]
    public void Falla_con_origenes_cors_inseguros_o_mal_formados(string origen)
    {
        Obtener<CorsOptions>(new()
        {
            ["Cors:OrigenesPermitidos:0"] = origen,
            ["Cors:SegundosCachePreflight"] = "600"
        }, CorsOptions.Seccion).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Falla_si_no_hay_origenes_cors()
    {
        Obtener<CorsOptions>(new() { ["Cors:SegundosCachePreflight"] = "600" }, CorsOptions.Seccion)
            .Should().Throw<InvalidOperationException>().WithMessage("*OrigenesPermitidos*");
    }

    [Fact]
    public void Acepta_un_origen_cors_valido()
    {
        Obtener<CorsOptions>(new()
        {
            ["Cors:OrigenesPermitidos:0"] = "https://consultas.ejemplo.com",
            ["Cors:SegundosCachePreflight"] = "600"
        }, CorsOptions.Seccion).Should().NotThrow();
    }

    [Fact]
    public void Falla_si_el_maximo_mensual_supera_al_anual()
    {
        Obtener<CupoConsultasOptions>(new()
        {
            ["CupoConsultas:Reglas:0:Especialidad"] = "Nutrición",
            ["CupoConsultas:Reglas:0:Modalidad"] = "Presencial",
            ["CupoConsultas:Reglas:0:MaximoAnual"] = "1",
            ["CupoConsultas:Reglas:0:MaximoMensual"] = "2"
        }, CupoConsultasOptions.Seccion).Should().Throw<InvalidOperationException>().WithMessage("*MaximoMensual*");
    }

    [Fact]
    public void Falla_si_una_regla_de_cupo_no_declara_la_modalidad()
    {
        Obtener<CupoConsultasOptions>(new()
        {
            ["CupoConsultas:Reglas:0:Especialidad"] = "Nutrición",
            ["CupoConsultas:Reglas:0:MaximoAnual"] = "6",
            ["CupoConsultas:Reglas:0:MaximoMensual"] = "1"
        }, CupoConsultasOptions.Seccion).Should().Throw<InvalidOperationException>().WithMessage("*Modalidad*");
    }

    [Fact]
    public void Falla_con_una_zona_horaria_inexistente()
    {
        Obtener<AgendaOptions>(new()
        {
            ["Agenda:ZonaHoraria"] = "Marte/Olympus_Mons",
            ["Agenda:HorasMinimasCancelacion"] = "24",
            ["Agenda:DiasMaximosAnticipacion"] = "365"
        }, AgendaOptions.Seccion).Should().Throw<InvalidOperationException>().WithMessage("*ZonaHoraria*");
    }

    [Fact]
    public void Falla_si_un_usuario_inicial_tiene_password_debil_o_rol_inexistente()
    {
        Obtener<UsuariosInicialesOptions>(new()
        {
            ["UsuariosIniciales:Usuarios:0:NombreUsuario"] = "admin",
            ["UsuariosIniciales:Usuarios:0:Password"] = "corta",
            ["UsuariosIniciales:Usuarios:0:Rol"] = "SuperUsuario"
        }, UsuariosInicialesOptions.Seccion).Should().Throw<InvalidOperationException>()
            .Where(e => e.Message.Contains("Password") && e.Message.Contains("Rol"));
    }

    [Fact]
    public void Falla_si_falta_la_cadena_de_conexion()
    {
        Obtener<PersistenciaOptions>(new() { ["Persistencia:CargarDatosDemo"] = "false" }, PersistenciaOptions.Seccion)
            .Should().Throw<InvalidOperationException>().WithMessage("*CadenaConexion*");
    }
}
