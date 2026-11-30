using System.Text;
using ConsultasPlan.Common;
using ConsultasPlan.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ConsultasPlan.Tests.Web;

public class ManejadorGlobalDeExcepcionesTests
{
    private static async Task<(int Status, string Cuerpo)> Manejar(Exception excepcion, bool solicitudCancelada = false)
    {
        var servicios = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var contexto = new DefaultHttpContext
        {
            RequestServices = servicios,
            RequestAborted = new CancellationToken(solicitudCancelada)
        };
        contexto.Response.Body = new MemoryStream();
        var manejador = new ManejadorGlobalDeExcepciones(
            servicios.GetRequiredService<IProblemDetailsService>(),
            NullLogger<ManejadorGlobalDeExcepciones>.Instance);

        await manejador.TryHandleAsync(contexto, excepcion, CancellationToken.None);

        return (contexto.Response.StatusCode, Encoding.UTF8.GetString(((MemoryStream)contexto.Response.Body).ToArray()));
    }

    [Fact]
    public async Task Un_error_inesperado_responde_500_sin_exponer_el_detalle_interno()
    {
        var (status, cuerpo) = await Manejar(new InvalidOperationException("cadena de conexion secreta"));

        status.Should().Be(StatusCodes.Status500InternalServerError);
        cuerpo.Should().Contain(CodigosHttp.ErrorInterno).And.NotContain("secreta").And.NotContain("InvalidOperationException");
    }

    [Fact]
    public async Task Una_modificacion_concurrente_responde_409_con_codigo_especifico()
    {
        var (status, cuerpo) = await Manejar(new DbUpdateConcurrencyException());

        status.Should().Be(StatusCodes.Status409Conflict);
        cuerpo.Should().Contain(CodigosError.ModificacionConcurrente);
    }

    [Fact]
    public async Task Un_error_de_base_que_no_es_de_unicidad_se_trata_como_error_interno()
    {
        var (status, cuerpo) = await Manejar(new DbUpdateException("FOREIGN KEY constraint failed"));

        status.Should().Be(StatusCodes.Status500InternalServerError);
        cuerpo.Should().Contain(CodigosHttp.ErrorInterno).And.NotContain("FOREIGN KEY");
    }

    [Theory]
    [InlineData(TipoError.NoEncontrado, StatusCodes.Status404NotFound)]
    [InlineData(TipoError.Conflicto, StatusCodes.Status409Conflict)]
    [InlineData(TipoError.ReglaDeNegocio, StatusCodes.Status422UnprocessableEntity)]
    public async Task Mapea_cada_tipo_de_error_de_negocio_a_su_estado_http(TipoError tipo, int esperado)
    {
        var (status, cuerpo) = await Manejar(new NegocioException(new ErrorNegocio("CODIGO_PRUEBA", "Mensaje de prueba.", tipo)));

        status.Should().Be(esperado);
        cuerpo.Should().Contain("CODIGO_PRUEBA").And.Contain("Mensaje de prueba.");
    }

    [Fact]
    public async Task Una_solicitud_cancelada_por_el_cliente_no_se_trata_como_error()
    {
        var (status, cuerpo) = await Manejar(new OperationCanceledException(), solicitudCancelada: true);

        status.Should().Be(499);
        cuerpo.Should().BeEmpty();
    }
}
