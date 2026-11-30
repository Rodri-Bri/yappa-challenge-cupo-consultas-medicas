using ConsultasPlan.Configuration;
using ConsultasPlan.Security;
using ConsultasPlan.Tests.Soporte;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace ConsultasPlan.Tests.Seguridad;

public sealed class ControlIntentosLoginTests : IDisposable
{
    private const int IntentosPermitidos = 3;
    private const int MinutosBloqueo = 15;

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly FakeTimeProvider _reloj = Fechas.Reloj();
    private readonly ControlIntentosLogin _control;

    public ControlIntentosLoginTests()
    {
        _control = new ControlIntentosLogin(_cache, Options.Create(new LimiteLoginOptions
        {
            IntentosPorVentana = 5,
            VentanaSegundos = 60,
            IntentosFallidosPorUsuario = IntentosPermitidos,
            MinutosBloqueoUsuario = MinutosBloqueo
        }), _reloj);
    }

    private void Fallar(string usuario, int veces)
    {
        for (var intento = 0; intento < veces; intento++)
        {
            _control.RegistrarFallo(usuario);
        }
    }

    [Fact]
    public void Bloquea_al_alcanzar_los_intentos_fallidos_permitidos()
    {
        Fallar("operador", IntentosPermitidos - 1);
        _control.EstaBloqueado("operador").Should().BeFalse();

        _control.RegistrarFallo("operador");

        _control.EstaBloqueado("operador").Should().BeTrue();
    }

    [Fact]
    public void El_bloqueo_no_distingue_mayusculas_ni_espacios()
    {
        Fallar(" Operador ", IntentosPermitidos);

        _control.EstaBloqueado("OPERADOR").Should().BeTrue();
    }

    [Fact]
    public void El_bloqueo_vence_pasado_el_tiempo_configurado()
    {
        Fallar("operador", IntentosPermitidos);

        _reloj.Advance(TimeSpan.FromMinutes(MinutosBloqueo + 1));

        _control.EstaBloqueado("operador").Should().BeFalse();
    }

    [Fact]
    public void Un_inicio_de_sesion_exitoso_reinicia_el_contador()
    {
        Fallar("operador", IntentosPermitidos - 1);

        _control.Reiniciar("operador");
        _control.RegistrarFallo("operador");

        _control.EstaBloqueado("operador").Should().BeFalse();
    }

    [Fact]
    public void Bloquear_un_usuario_no_afecta_a_otros()
    {
        Fallar("operador", IntentosPermitidos);

        _control.EstaBloqueado("administrador").Should().BeFalse();
    }

    public void Dispose() => _cache.Dispose();
}
