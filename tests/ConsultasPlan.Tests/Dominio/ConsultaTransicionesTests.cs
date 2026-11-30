using ConsultasPlan.Common;
using ConsultasPlan.Models;

namespace ConsultasPlan.Tests.Dominio;

public class ConsultaTransicionesTests
{
    private static readonly DateTime Ahora = new(2026, 6, 15, 12, 0, 0);
    private static readonly ReglasAgenda Reglas = new(HorasMinimasCancelacion: 24);

    private static Consulta ConsultaEn(DateTime fecha, EstadoConsulta estado = EstadoConsulta.Pendiente) =>
        new() { Id = 1, FechaHora = fecha, Estado = estado };

    private static string CodigoAlCambiar(Consulta consulta, EstadoConsulta destino)
    {
        var accion = () => consulta.CambiarEstado(destino, Ahora, Reglas);
        return accion.Should().Throw<NegocioException>().Which.Error.Codigo;
    }

    [Fact]
    public void Cancela_con_exactamente_24_horas_de_anticipacion()
    {
        var consulta = ConsultaEn(Ahora.AddHours(Reglas.HorasMinimasCancelacion));

        consulta.CambiarEstado(EstadoConsulta.Cancelado, Ahora, Reglas);

        consulta.Estado.Should().Be(EstadoConsulta.Cancelado);
    }

    [Theory]
    [InlineData(23.99)]
    [InlineData(23)]
    [InlineData(1)]
    [InlineData(-5)]
    public void No_cancela_con_menos_de_24_horas(double horas)
    {
        var consulta = ConsultaEn(Ahora.AddHours(horas));

        CodigoAlCambiar(consulta, EstadoConsulta.Cancelado).Should().Be(CodigosError.CancelacionFueraDePlazo);
        consulta.Estado.Should().Be(EstadoConsulta.Pendiente);
    }

    [Theory]
    [InlineData(EstadoConsulta.Cancelado)]
    [InlineData(EstadoConsulta.Atendido)]
    [InlineData(EstadoConsulta.Inasistencia)]
    public void Los_estados_finales_no_admiten_cambios(EstadoConsulta final)
    {
        var consulta = ConsultaEn(Ahora.AddDays(5), final);

        foreach (var destino in Enum.GetValues<EstadoConsulta>())
        {
            CodigoAlCambiar(consulta, destino).Should().Be(CodigosError.TransicionDeEstadoInvalida);
        }
    }

    [Fact]
    public void Una_consulta_cancelada_no_puede_reactivarse_para_saltear_el_cupo()
    {
        var consulta = ConsultaEn(Ahora.AddDays(5), EstadoConsulta.Cancelado);

        CodigoAlCambiar(consulta, EstadoConsulta.Pendiente).Should().Be(CodigosError.TransicionDeEstadoInvalida);
        CodigoAlCambiar(consulta, EstadoConsulta.Confirmado).Should().Be(CodigosError.TransicionDeEstadoInvalida);
    }

    [Fact]
    public void No_registra_atencion_de_una_consulta_futura()
    {
        CodigoAlCambiar(ConsultaEn(Ahora.AddMinutes(1)), EstadoConsulta.Atendido).Should().Be(CodigosError.AtencionDeConsultaFutura);
    }

    [Fact]
    public void No_registra_atencion_de_una_consulta_de_otro_anio()
    {
        CodigoAlCambiar(ConsultaEn(new DateTime(2025, 12, 30, 10, 0, 0)), EstadoConsulta.Atendido).Should().Be(CodigosError.AtencionFueraDelAnio);
    }

    [Fact]
    public void Registra_atencion_de_una_consulta_pasada_del_anio()
    {
        var consulta = ConsultaEn(Ahora.AddHours(-2), EstadoConsulta.Confirmado);

        consulta.CambiarEstado(EstadoConsulta.Atendido, Ahora, Reglas);

        consulta.Estado.Should().Be(EstadoConsulta.Atendido);
    }

    [Fact]
    public void No_registra_inasistencia_de_una_consulta_futura()
    {
        CodigoAlCambiar(ConsultaEn(Ahora.AddHours(3)), EstadoConsulta.Inasistencia).Should().Be(CodigosError.InasistenciaDeConsultaFutura);
    }

    [Fact]
    public void No_confirma_una_consulta_vencida()
    {
        CodigoAlCambiar(ConsultaEn(Ahora.AddHours(-1)), EstadoConsulta.Confirmado).Should().Be(CodigosError.ConfirmacionFueraDeTermino);
    }

    [Fact]
    public void Una_consulta_no_puede_volver_a_pendiente()
    {
        CodigoAlCambiar(ConsultaEn(Ahora.AddDays(3), EstadoConsulta.Confirmado), EstadoConsulta.Pendiente).Should().Be(CodigosError.TransicionDeEstadoInvalida);
    }

    [Fact]
    public void Informa_las_transiciones_permitidas_de_una_consulta_futura()
    {
        ConsultaEn(Ahora.AddDays(3)).TransicionesPermitidas(Ahora, Reglas)
            .Should().BeEquivalentTo([EstadoConsulta.Confirmado, EstadoConsulta.Cancelado]);
    }

    [Fact]
    public void Informa_las_transiciones_permitidas_de_una_consulta_pasada()
    {
        ConsultaEn(Ahora.AddHours(-3)).TransicionesPermitidas(Ahora, Reglas)
            .Should().BeEquivalentTo([EstadoConsulta.Atendido, EstadoConsulta.Inasistencia]);
    }
}
