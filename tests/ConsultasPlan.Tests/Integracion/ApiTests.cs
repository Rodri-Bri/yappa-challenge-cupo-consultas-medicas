using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using System.Text;
using ConsultasPlan.Common;
using ConsultasPlan.Configuration;
using ConsultasPlan.Contracts.Afiliados;
using ConsultasPlan.Contracts.Agenda;
using ConsultasPlan.Contracts.Auth;
using ConsultasPlan.Contracts.Consultas;
using ConsultasPlan.Models;
using ConsultasPlan.Security;
using ConsultasPlan.Tests.Soporte;
using ConsultasPlan.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Tests.Integracion;

public sealed class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const int RobertoSeisConsultas = 3;
    private const int SofiaConsultaEnJunio = 4;
    private const int CarolinaSinConsultasFuturas = 8;
    private const int LicJulietaArana = 4;
    private const int DrRios = 1;

    private static StringContent JsonCrudo(string json) => new(json, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> LeerJson(HttpResponseMessage respuesta) =>
        JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;

    [Fact]
    public async Task Sin_token_responde_401_con_problem_details()
    {
        var respuesta = await factory.CreateClient().GetAsync("/consultas");

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        (await LeerJson(respuesta)).GetProperty("codigo").GetString().Should().Be(CodigosHttp.NoAutenticado);
    }

    private static string TokenFirmadoCon(string clave) =>
        new GeneradorTokenJwt(Options.Create(new JwtOptions
        {
            Issuer = ApiFactory.Emisor,
            Audience = ApiFactory.Audiencia,
            SigningKey = clave,
            ExpiracionMinutos = 30
        }), Fechas.Reloj()).Generar(new Usuario { Id = 1, NombreUsuario = ApiFactory.UsuarioAdministrador, Rol = Roles.Administrador }).Token;

    [Fact]
    public async Task Rechaza_un_token_completo_y_vigente_firmado_con_otra_clave()
    {
        var cliente = factory.CreateClient();

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFirmadoCon(ApiFactory.ClaveDeFirma));
        (await cliente.GetAsync("/consultas")).StatusCode.Should().Be(HttpStatusCode.OK);

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            TokenFirmadoCon("otra-clave-de-firma-de-un-atacante-con-mas-de-32-bytes"));
        (await cliente.GetAsync("/consultas")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Las_fechas_de_auditoria_se_devuelven_en_utc_tambien_al_leer()
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var detalle = await LeerJson(await cliente.GetAsync("/consultas/1"));
        var afiliado = await LeerJson(await cliente.GetAsync("/afiliados/1"));

        detalle.GetProperty("fechaCreacion").GetString().Should().EndWith("Z");
        afiliado.GetProperty("fechaAlta").GetString().Should().EndWith("Z");
        detalle.GetProperty("fechaHora").GetString().Should().NotEndWith("Z");
    }

    [Fact]
    public async Task Solo_el_administrador_puede_reactivar_afiliados()
    {
        var operador = await factory.ClienteAutenticadoAsync(ApiFactory.UsuarioOperador);

        var respuesta = await operador.PostAsJsonAsync("/afiliados/reactivacion", new ReactivarAfiliadoRequest("28445123"), Json.Opciones);

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Expone_los_parametros_de_agenda_configurados()
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var parametros = await cliente.GetFromJsonAsync<ParametrosAgendaResponse>("/agenda/parametros", Json.Opciones);

        var agenda = factory.Services.GetRequiredService<IOptions<AgendaOptions>>().Value;
        parametros.Should().Be(new ParametrosAgendaResponse(agenda.ZonaHoraria, agenda.HorasMinimasCancelacion, agenda.DiasMaximosAnticipacion));
    }

    [Theory]
    [InlineData(ApiFactory.UsuarioAdministrador, "incorrecta-1234")]
    [InlineData("usuario.inexistente", ApiFactory.Password)]
    public async Task Login_fallido_no_revela_si_el_usuario_existe(string usuario, string password)
    {
        var respuesta = await factory.CreateClient().PostAsJsonAsync("/auth/login", new LoginRequest(usuario, password));

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var cuerpo = await LeerJson(respuesta);
        cuerpo.GetProperty("codigo").GetString().Should().Be(CodigosHttp.CredencialesInvalidas);
        cuerpo.GetProperty("detail").GetString().Should().Be("Usuario o contraseña incorrectos.");
    }

    [Fact]
    public async Task Login_exitoso_devuelve_token_con_rol_y_expiracion()
    {
        var respuesta = await factory.CreateClient().PostAsJsonAsync("/auth/login",
            new LoginRequest(ApiFactory.UsuarioOperador.ToUpperInvariant(), ApiFactory.Password));

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var sesion = await respuesta.Content.ReadFromJsonAsync<LoginResponse>(Json.Opciones);
        sesion!.Rol.Should().Be("Operador");
        sesion.Token.Split('.').Should().HaveCount(3);
        sesion.ExpiraEnUtc.Should().Be(Fechas.AhoraUtc.UtcDateTime.AddMinutes(60));
    }

    [Fact]
    public async Task El_operador_no_puede_dar_de_baja_afiliados()
    {
        var cliente = await factory.ClienteAutenticadoAsync(ApiFactory.UsuarioOperador);

        var respuesta = await cliente.DeleteAsync($"/afiliados/{CarolinaSinConsultasFuturas}");

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LeerJson(respuesta)).GetProperty("codigo").GetString().Should().Be(CodigosHttp.SinPermisos);
    }

    [Fact]
    public async Task El_listado_de_afiliados_no_expone_campos_internos()
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var cuerpo = await cliente.GetStringAsync("/afiliados");

        cuerpo.Should().NotContain("consultasUsadas").And.NotContain("isActive").And.NotContain("passwordHash");
    }

    [Fact]
    public async Task Rechaza_la_consulta_que_excede_el_cupo_anual_de_nutricion()
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var respuesta = await cliente.PostAsJsonAsync("/consultas", new CrearConsultaRequest(
            RobertoSeisConsultas, LicJulietaArana, ModalidadConsulta.Presencial, new DateTime(2026, 9, 7, 10, 0, 0), "Control"), Json.Opciones);

        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await LeerJson(respuesta)).GetProperty("codigo").GetString().Should().Be(CodigosError.CupoAnualAgotado);
    }

    [Fact]
    public async Task Aplica_el_tope_mensual_y_permite_el_mes_siguiente()
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var mismoMes = await cliente.PostAsJsonAsync("/consultas", new CrearConsultaRequest(
            SofiaConsultaEnJunio, LicJulietaArana, ModalidadConsulta.Presencial, new DateTime(2026, 6, 22, 10, 0, 0), "Control"), Json.Opciones);
        var mesSiguiente = await cliente.PostAsJsonAsync("/consultas", new CrearConsultaRequest(
            SofiaConsultaEnJunio, LicJulietaArana, ModalidadConsulta.Presencial, new DateTime(2026, 7, 6, 10, 0, 0), "Control"), Json.Opciones);

        mismoMes.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await LeerJson(mismoMes)).GetProperty("codigo").GetString().Should().Be(CodigosError.CupoMensualAgotado);
        mesSiguiente.StatusCode.Should().Be(HttpStatusCode.Created);
        mesSiguiente.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task Devuelve_los_errores_de_validacion_por_campo()
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var respuesta = await cliente.PostAsync("/consultas", JsonCrudo(
            """{"afiliadoId":0,"profesionalId":1,"modalidad":"Presencial","fechaHora":"2020-01-01T10:00","motivo":""}"""));

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var errores = (await LeerJson(respuesta)).GetProperty("errors");
        errores.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("afiliadoId", "fechaHora", "motivo");
    }

    [Theory]
    [InlineData("""{"afiliadoId":1,"profesionalId":1,"modalidad":"Presencial","fechaHora":"2026-07-01T10:00","motivo":"abc","estado":"Atendido"}""")]
    [InlineData("""{"afiliadoId":1,"profesionalId":1,"modalidad":0,"fechaHora":"2026-07-01T10:00","motivo":"abc"}""")]
    [InlineData("""{"afiliadoId":"1 OR 1=1","profesionalId":1,"modalidad":"Presencial","fechaHora":"2026-07-01T10:00","motivo":"abc"}""")]
    public async Task Rechaza_campos_no_admitidos_y_tipos_incorrectos(string json)
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var respuesta = await cliente.PostAsync("/consultas", JsonCrudo(json));

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await respuesta.Content.ReadAsStringAsync()).Should().NotContain("System.").And.NotContain("ConsultasPlan.");
    }

    [Fact]
    public async Task La_cancelacion_ya_no_se_puede_hacer_con_get()
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var respuesta = await cliente.GetAsync("/consultas/cancelar/1");

        respuesta.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task No_permite_reactivar_una_consulta_cancelada()
    {
        var cliente = await factory.ClienteAutenticadoAsync();
        var creada = await cliente.PostAsJsonAsync("/consultas", new CrearConsultaRequest(
            1, DrRios, ModalidadConsulta.Presencial, new DateTime(2026, 10, 5, 9, 0, 0), "Chequeo"), Json.Opciones);
        var consulta = await creada.Content.ReadFromJsonAsync<ConsultaDetalleResponse>(Json.Opciones);

        (await cliente.PostAsync($"/consultas/{consulta!.Id}/cancelacion", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        var reactivar = await cliente.PutAsJsonAsync($"/consultas/{consulta.Id}/estado",
            new ActualizarEstadoRequest(EstadoConsulta.Pendiente), Json.Opciones);

        reactivar.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await LeerJson(reactivar)).GetProperty("codigo").GetString().Should().Be(CodigosError.TransicionDeEstadoInvalida);
    }

    [Fact]
    public async Task Cors_permite_solo_el_origen_configurado()
    {
        var cliente = factory.CreateClient();

        var permitido = await cliente.SendAsync(Preflight(ApiFactory.OrigenPermitido));
        var denegado = await cliente.SendAsync(Preflight("https://sitio-malicioso.example"));

        permitido.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(ApiFactory.OrigenPermitido);
        permitido.Headers.Contains("Access-Control-Allow-Credentials").Should().BeFalse();
        denegado.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task Agrega_cabeceras_de_seguridad_y_evita_cache_de_datos_personales()
    {
        var cliente = await factory.ClienteAutenticadoAsync();

        var respuesta = await cliente.GetAsync("/afiliados");

        respuesta.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        respuesta.Headers.GetValues("X-Frame-Options").Should().Equal("DENY");
        respuesta.Headers.GetValues("Content-Security-Policy").Single().Should().Contain("default-src 'none'");
        respuesta.Headers.CacheControl!.NoStore.Should().BeTrue();
    }

    [Fact]
    public void La_aplicacion_no_inicia_si_falta_la_clave_jwt()
    {
        using var sinClave = new ApiFactorySinClave();

        var iniciar = () => sinClave.CreateClient();

        iniciar.Should().Throw<Exception>().Where(e => e.ToString().Contains("Jwt:SigningKey"));
    }

    private static HttpRequestMessage Preflight(string origen)
    {
        var solicitud = new HttpRequestMessage(HttpMethod.Options, "/consultas");
        solicitud.Headers.Add("Origin", origen);
        solicitud.Headers.Add("Access-Control-Request-Method", "POST");
        solicitud.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return solicitud;
    }

    private sealed class ApiFactorySinClave : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            foreach (var (clave, valor) in ApiFactory.ConfiguracionValida(Path.Combine(Path.GetTempPath(), $"sin-clave-{Guid.NewGuid():N}.db")))
            {
                builder.UseSetting(clave, clave == "Jwt:SigningKey" ? string.Empty : valor);
            }
        }
    }
}
