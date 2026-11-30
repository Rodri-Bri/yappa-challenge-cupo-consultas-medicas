using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using ConsultasPlan.Contracts.Auth;
using ConsultasPlan.Web;

namespace ConsultasPlan.Tests.Integracion;

public sealed class ApiFactoryConLimiteEstricto : ApiFactory
{
    public const int IntentosPermitidos = 2;

    protected override IReadOnlyDictionary<string, string?> AjustesDeConfiguracion() =>
        new Dictionary<string, string?> { ["LimiteLogin:IntentosPorVentana"] = IntentosPermitidos.ToString(System.Globalization.CultureInfo.InvariantCulture) };
}

public sealed class OperacionTests(ApiFactoryConLimiteEstricto factory) : IClassFixture<ApiFactoryConLimiteEstricto>
{
    [Fact]
    public async Task El_health_check_es_publico_y_no_expone_detalles()
    {
        var respuesta = await factory.CreateClient().GetAsync("/health");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        (await respuesta.Content.ReadAsStringAsync()).Should().Be("Healthy");
    }

    [Fact]
    public async Task Limita_los_intentos_de_login_por_ip()
    {
        var cliente = factory.CreateClient();
        var credenciales = new LoginRequest("usuario.cualquiera", "clave-incorrecta");

        for (var intento = 0; intento < ApiFactoryConLimiteEstricto.IntentosPermitidos; intento++)
        {
            (await cliente.PostAsJsonAsync("/auth/login", credenciales)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        var bloqueado = await cliente.PostAsJsonAsync("/auth/login", credenciales);

        bloqueado.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        var cuerpo = JsonDocument.Parse(await bloqueado.Content.ReadAsStringAsync()).RootElement;
        cuerpo.GetProperty("codigo").GetString().Should().Be(CodigosHttp.DemasiadasSolicitudes);
    }
}
