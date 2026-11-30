using ConsultasPlan.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace ConsultasPlan.Tests.Configuracion;

public class HostsYProxyTests
{
    private sealed class Entorno(string nombre) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = nombre;
        public string ApplicationName { get; set; } = "ConsultasPlan";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static Action Validar(string? hosts, string entorno) => () =>
        HostsPermitidos.Validar(
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["AllowedHosts"] = hosts }).Build(),
            new Entorno(entorno));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Falla_si_no_se_configuran_los_hosts_permitidos(string? hosts)
    {
        Validar(hosts, Environments.Production).Should().Throw<InvalidOperationException>().WithMessage("*AllowedHosts*");
    }

    [Fact]
    public void No_permite_el_comodin_fuera_de_development()
    {
        Validar("consultas.ejemplo.com;*", Environments.Production).Should().Throw<InvalidOperationException>();
        Validar("*", Environments.Development).Should().NotThrow();
    }

    [Fact]
    public void Acepta_hosts_explicitos_en_produccion()
    {
        Validar("consultas.ejemplo.com;api.consultas.ejemplo.com", Environments.Production).Should().NotThrow();
    }

    [Fact]
    public void Falla_con_una_ip_de_proxy_invalida()
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Proxy:ProxiesConocidos:0"] = "10.0.0.300" })
            .Build();

        var obtener = () => configuracion.ObtenerOpcionesValidadas<ProxyOptions>(ProxyOptions.Seccion);

        obtener.Should().Throw<InvalidOperationException>().WithMessage("*10.0.0.300*");
    }
}
