using ConsultasPlan.Common;
using ConsultasPlan.Models.Cupos;
using ConsultasPlan.Models;

namespace ConsultasPlan.Tests.Dominio;

public class PoliticaCupoTests
{
    private const string Nutricion = "Nutrición";
    private static readonly ReglaCupo Regla = new(Nutricion, ModalidadConsulta.Presencial, MaximoAnual: 6, MaximoMensual: 1);

    private static ConsultaComputable Consulta(
        int anio, int mes,
        EstadoConsulta estado = EstadoConsulta.Atendido,
        ModalidadConsulta modalidad = ModalidadConsulta.Presencial,
        string especialidad = Nutricion) =>
        new(new DateTime(anio, mes, 10, 10, 0, 0), estado, modalidad, especialidad);

    private static List<ConsultaComputable> ConsultasEnMeses(int anio, params int[] meses) =>
        meses.Select(mes => Consulta(anio, mes)).ToList();

    [Fact]
    public void Permite_la_primera_consulta_del_anio()
    {
        PoliticaCupo.Evaluar(Regla, [], new DateTime(2026, 3, 5, 9, 0, 0)).Should().BeNull();
    }

    [Fact]
    public void Permite_la_sexta_consulta_en_un_mes_libre()
    {
        var historial = ConsultasEnMeses(2026, 1, 2, 3, 4, 5);

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 7, 1, 9, 0, 0)).Should().BeNull();
    }

    [Fact]
    public void Rechaza_la_septima_consulta_del_anio()
    {
        var historial = ConsultasEnMeses(2026, 1, 2, 3, 4, 5, 6);

        var error = PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 8, 1, 9, 0, 0));

        error!.Codigo.Should().Be(CodigosError.CupoAnualAgotado);
    }

    [Fact]
    public void Rechaza_una_segunda_consulta_en_el_mismo_mes()
    {
        var historial = ConsultasEnMeses(2026, 4);

        var error = PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 4, 28, 9, 0, 0));

        error!.Codigo.Should().Be(CodigosError.CupoMensualAgotado);
    }

    [Fact]
    public void Una_consulta_futura_pendiente_reserva_el_cupo_de_su_mes()
    {
        List<ConsultaComputable> historial = [Consulta(2026, 9, EstadoConsulta.Pendiente)];

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 9, 2, 9, 0, 0))!.Codigo.Should().Be(CodigosError.CupoMensualAgotado);
    }

    [Theory]
    [InlineData(EstadoConsulta.Pendiente)]
    [InlineData(EstadoConsulta.Confirmado)]
    [InlineData(EstadoConsulta.Atendido)]
    [InlineData(EstadoConsulta.Inasistencia)]
    public void Los_estados_que_no_son_cancelado_consumen_cupo(EstadoConsulta estado)
    {
        List<ConsultaComputable> historial = [Consulta(2026, 5, estado)];

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 5, 20, 9, 0, 0)).Should().NotBeNull();
    }

    [Fact]
    public void Las_consultas_canceladas_no_consumen_cupo()
    {
        var historial = Enumerable.Range(1, Regla.MaximoAnual).Select(mes => Consulta(2026, mes, EstadoConsulta.Cancelado)).ToList();

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 6, 20, 9, 0, 0)).Should().BeNull();
    }

    [Fact]
    public void Las_consultas_virtuales_no_consumen_cupo_presencial()
    {
        var historial = Enumerable.Range(1, Regla.MaximoAnual).Select(mes => Consulta(2026, mes, modalidad: ModalidadConsulta.Virtual)).ToList();

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 6, 20, 9, 0, 0)).Should().BeNull();
    }

    [Fact]
    public void Las_consultas_de_otra_especialidad_no_consumen_cupo()
    {
        var historial = Enumerable.Range(1, Regla.MaximoAnual).Select(mes => Consulta(2026, mes, especialidad: "Cardiología")).ToList();

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 6, 20, 9, 0, 0)).Should().BeNull();
    }

    [Fact]
    public void Las_consultas_del_anio_anterior_no_se_acumulan_ni_descuentan()
    {
        var historial = ConsultasEnMeses(2025, 7, 8, 9, 10, 11, 12);

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2026, 1, 5, 9, 0, 0)).Should().BeNull();
    }

    [Fact]
    public void El_cupo_se_evalua_sobre_el_anio_de_la_consulta_solicitada_y_no_sobre_el_actual()
    {
        var historial = ConsultasEnMeses(2026, 1, 2, 3, 4, 5, 6);

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2027, 1, 15, 9, 0, 0)).Should().BeNull();
    }

    [Fact]
    public void Diciembre_y_enero_son_meses_distintos_para_el_limite_mensual()
    {
        List<ConsultaComputable> historial = [new(new DateTime(2026, 12, 31, 18, 0, 0), EstadoConsulta.Pendiente, ModalidadConsulta.Presencial, Nutricion)];

        PoliticaCupo.Evaluar(Regla, historial, new DateTime(2027, 1, 1, 9, 0, 0)).Should().BeNull();
    }

    [Theory]
    [InlineData("nutricion")]
    [InlineData("NUTRICIÓN")]
    [InlineData("  Nutrición ")]
    public void La_especialidad_se_compara_sin_importar_mayusculas_tildes_ni_espacios(string especialidad)
    {
        Regla.Aplica(especialidad, ModalidadConsulta.Presencial).Should().BeTrue();
    }

    [Fact]
    public void La_regla_no_aplica_a_consultas_virtuales()
    {
        Regla.Aplica(Nutricion, ModalidadConsulta.Virtual).Should().BeFalse();
    }

    [Fact]
    public void El_resumen_informa_utilizadas_disponibles_y_meses()
    {
        List<ConsultaComputable> historial =
        [
            Consulta(2026, 2),
            Consulta(2026, 5, EstadoConsulta.Inasistencia),
            Consulta(2026, 7, EstadoConsulta.Cancelado),
            Consulta(2026, 8, modalidad: ModalidadConsulta.Virtual),
            Consulta(2025, 12)
        ];

        var resumen = PoliticaCupo.Resumir(Regla, historial, 2026, new DateTime(2026, 3, 1));

        resumen.Utilizadas.Should().Be(2);
        resumen.Disponibles.Should().Be(4);
        resumen.MesesUtilizados.Should().Equal(2, 5);
        resumen.MesesCompletos.Should().Equal(2, 5);
    }

    [Fact]
    public void El_cupo_disponible_no_acumula_meses_pasados()
    {
        var resumen = PoliticaCupo.Resumir(Regla, [], 2026, new DateTime(2026, 12, 2, 9, 0, 0));

        resumen.Utilizadas.Should().Be(0);
        resumen.Disponibles.Should().Be(1);
    }

    [Fact]
    public void El_cupo_disponible_descuenta_los_meses_ya_utilizados_que_quedan_por_delante()
    {
        var historial = ConsultasEnMeses(2026, 10, 11);

        PoliticaCupo.Resumir(Regla, historial, 2026, new DateTime(2026, 10, 5)).Disponibles.Should().Be(1);
    }

    [Fact]
    public void Un_anio_pasado_no_tiene_cupo_disponible_y_uno_futuro_tiene_el_maximo()
    {
        PoliticaCupo.Resumir(Regla, [], 2025, new DateTime(2026, 3, 1)).Disponibles.Should().Be(0);
        PoliticaCupo.Resumir(Regla, [], 2027, new DateTime(2026, 3, 1)).Disponibles.Should().Be(Regla.MaximoAnual);
    }

    [Fact]
    public void Con_tope_mensual_mayor_a_uno_un_mes_solo_se_completa_al_alcanzarlo()
    {
        var regla = Regla with { MaximoMensual = 2 };
        var historial = ConsultasEnMeses(2026, 4, 4, 5);

        var resumen = PoliticaCupo.Resumir(regla, historial, 2026, new DateTime(2026, 4, 1));

        resumen.MesesUtilizados.Should().Equal(4, 5);
        resumen.MesesCompletos.Should().Equal(4);
    }

    [Fact]
    public void El_resumen_nunca_informa_disponibles_negativas()
    {
        var historial = ConsultasEnMeses(2026, 1, 2, 3, 4, 5, 6, 7);

        PoliticaCupo.Resumir(Regla, historial, 2026, new DateTime(2026, 8, 1)).Disponibles.Should().Be(0);
    }
}
