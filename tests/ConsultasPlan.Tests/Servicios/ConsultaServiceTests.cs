using ConsultasPlan.Common;
using ConsultasPlan.Configuration;
using ConsultasPlan.Contracts.Consultas;
using ConsultasPlan.Models;
using ConsultasPlan.Services;
using ConsultasPlan.Tests.Soporte;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Tests.Servicios;

public sealed class ConsultaServiceTests : IDisposable
{
    private readonly BaseDePrueba _base = new();
    private readonly RelojNegocio _reloj = Fechas.RelojNegocio();

    private static readonly CupoConsultasOptions Cupos = new()
    {
        Reglas = [new ReglaCupoOptions { Especialidad = "Nutrición", Modalidad = ModalidadConsulta.Presencial, MaximoAnual = 6, MaximoMensual = 1 }]
    };

    private ConsultaService CrearServicio(Data.AppDbContext contexto) =>
        new(contexto,
            new CupoConsultasService(contexto, Options.Create(Cupos), Fechas.RelojNegocio()),
            _reloj,
            Options.Create(Fechas.Agenda()),
            NullLogger<ConsultaService>.Instance);

    private async Task<ConsultaDetalleResponse> Crear(int afiliadoId, Profesional profesional, DateTime fecha,
        ModalidadConsulta modalidad = ModalidadConsulta.Presencial)
    {
        using var contexto = _base.CrearContexto();
        return await CrearServicio(contexto).CrearAsync(
            new CrearConsultaRequest(afiliadoId, profesional.Id, modalidad, fecha, "  Control   nutricional "), CancellationToken.None);
    }

    private async Task<string> CodigoDeErrorAlCrear(int afiliadoId, Profesional profesional, DateTime fecha,
        ModalidadConsulta modalidad = ModalidadConsulta.Presencial)
    {
        var accion = () => Crear(afiliadoId, profesional, fecha, modalidad);
        return (await accion.Should().ThrowAsync<NegocioException>()).Which.Error.Codigo;
    }

    [Fact]
    public async Task Crea_la_consulta_pendiente_normalizando_fecha_y_motivo()
    {
        var afiliado = _base.AgregarAfiliado("30111222");

        var creada = await Crear(afiliado.Id, _base.Nutricionista, new DateTime(2026, 7, 1, 10, 30, 45));

        creada.Estado.Should().Be(EstadoConsulta.Pendiente);
        creada.FechaHora.Should().Be(new DateTime(2026, 7, 1, 10, 30, 0));
        creada.Motivo.Should().Be("Control nutricional");
        creada.FechaCreacion.Should().Be(Fechas.AhoraUtc.UtcDateTime);
        creada.TransicionesPermitidas.Should().BeEquivalentTo([EstadoConsulta.Confirmado, EstadoConsulta.Cancelado]);
    }

    [Fact]
    public async Task Rechaza_la_septima_consulta_presencial_de_nutricion_del_anio()
    {
        var afiliado = _base.AgregarAfiliado("30111223");
        for (var mes = 1; mes <= Cupos.Reglas[0].MaximoAnual; mes++)
        {
            _base.AgregarConsulta(afiliado, _base.Nutricionista, new DateTime(2026, mes, 3, 10, 0, 0));
        }

        (await CodigoDeErrorAlCrear(afiliado.Id, _base.Nutricionista, new DateTime(2026, 9, 1, 10, 0, 0)))
            .Should().Be(CodigosError.CupoAnualAgotado);
    }

    [Fact]
    public async Task El_cupo_es_por_afiliado_y_no_por_profesional()
    {
        var afiliado = _base.AgregarAfiliado("30111224");
        _base.AgregarConsulta(afiliado, _base.Nutricionista, new DateTime(2026, 7, 2, 10, 0, 0), EstadoConsulta.Pendiente);

        (await CodigoDeErrorAlCrear(afiliado.Id, _base.OtraNutricionista, new DateTime(2026, 7, 20, 10, 0, 0)))
            .Should().Be(CodigosError.CupoMensualAgotado);
    }

    [Fact]
    public async Task Las_consultas_virtuales_de_nutricion_no_tienen_tope()
    {
        var afiliado = _base.AgregarAfiliado("30111225");
        _base.AgregarConsulta(afiliado, _base.Nutricionista, new DateTime(2026, 7, 2, 10, 0, 0), EstadoConsulta.Pendiente);

        var creada = await Crear(afiliado.Id, _base.Nutricionista, new DateTime(2026, 7, 20, 10, 0, 0), ModalidadConsulta.Virtual);

        creada.Modalidad.Should().Be(ModalidadConsulta.Virtual);
    }

    [Fact]
    public async Task Las_consultas_de_otras_especialidades_no_tienen_tope()
    {
        var afiliado = _base.AgregarAfiliado("30111226");
        _base.AgregarConsulta(afiliado, _base.Clinico, new DateTime(2026, 7, 2, 10, 0, 0), EstadoConsulta.Pendiente);

        var creada = await Crear(afiliado.Id, _base.Clinico, new DateTime(2026, 7, 20, 10, 0, 0));

        creada.Especialidad.Should().Be("Clínica Médica");
    }

    [Fact]
    public async Task Cancelar_una_consulta_libera_el_cupo_del_mes()
    {
        var afiliado = _base.AgregarAfiliado("30111227");
        var reservada = await Crear(afiliado.Id, _base.Nutricionista, new DateTime(2026, 8, 3, 10, 0, 0));

        using (var contexto = _base.CrearContexto())
        {
            await CrearServicio(contexto).CambiarEstadoAsync(reservada.Id, EstadoConsulta.Cancelado, CancellationToken.None);
        }

        var nueva = await Crear(afiliado.Id, _base.Nutricionista, new DateTime(2026, 8, 20, 10, 0, 0));
        nueva.Estado.Should().Be(EstadoConsulta.Pendiente);
    }

    [Fact]
    public async Task Rechaza_afiliado_inexistente_dado_de_baja_o_bloqueado()
    {
        var fecha = new DateTime(2026, 7, 1, 10, 0, 0);
        var deBaja = _base.AgregarAfiliado("30111228", activo: false);
        var bloqueado = _base.AgregarAfiliado("30111229", bloqueado: true);

        (await CodigoDeErrorAlCrear(9999, _base.Nutricionista, fecha)).Should().Be(CodigosError.AfiliadoReferenciadoInexistente);
        (await CodigoDeErrorAlCrear(deBaja.Id, _base.Nutricionista, fecha)).Should().Be(CodigosError.AfiliadoDadoDeBaja);
        (await CodigoDeErrorAlCrear(bloqueado.Id, _base.Nutricionista, fecha)).Should().Be(CodigosError.AfiliadoBloqueado);
    }

    [Fact]
    public async Task Rechaza_profesional_inexistente()
    {
        var afiliado = _base.AgregarAfiliado("30111230");
        var inexistente = new Profesional { Id = 9999 };

        (await CodigoDeErrorAlCrear(afiliado.Id, inexistente, new DateTime(2026, 7, 1, 10, 0, 0)))
            .Should().Be(CodigosError.ProfesionalReferenciadoInexistente);
    }

    [Fact]
    public async Task Rechaza_superposicion_de_horario_del_profesional_y_del_afiliado()
    {
        var fecha = new DateTime(2026, 7, 1, 10, 0, 0);
        var primero = _base.AgregarAfiliado("30111231");
        var segundo = _base.AgregarAfiliado("30111232");
        _base.AgregarConsulta(primero, _base.Clinico, fecha, EstadoConsulta.Pendiente);

        (await CodigoDeErrorAlCrear(segundo.Id, _base.Clinico, fecha)).Should().Be(CodigosError.HorarioProfesionalOcupado);
        (await CodigoDeErrorAlCrear(primero.Id, _base.Nutricionista, fecha)).Should().Be(CodigosError.HorarioAfiliadoOcupado);
    }

    [Fact]
    public async Task Un_horario_cancelado_vuelve_a_estar_disponible()
    {
        var fecha = new DateTime(2026, 7, 1, 10, 0, 0);
        var primero = _base.AgregarAfiliado("30111233");
        var segundo = _base.AgregarAfiliado("30111234");
        _base.AgregarConsulta(primero, _base.Clinico, fecha, EstadoConsulta.Cancelado);

        var creada = await Crear(segundo.Id, _base.Clinico, fecha);

        creada.AfiliadoId.Should().Be(segundo.Id);
    }

    [Fact]
    public void La_base_impide_dos_consultas_activas_del_mismo_profesional_en_el_mismo_horario()
    {
        var fecha = new DateTime(2026, 7, 1, 11, 0, 0);
        var primero = _base.AgregarAfiliado("30111235");
        var segundo = _base.AgregarAfiliado("30111236");
        _base.AgregarConsulta(primero, _base.Clinico, fecha, EstadoConsulta.Pendiente);

        var accion = () => _base.AgregarConsulta(segundo, _base.Clinico, fecha, EstadoConsulta.Pendiente);

        accion.Should().Throw<DbUpdateException>();
    }

    [Fact]
    public async Task Dos_cambios_de_estado_simultaneos_no_se_pisan()
    {
        var afiliado = _base.AgregarAfiliado("30111237");
        var consulta = _base.AgregarConsulta(afiliado, _base.Clinico, new DateTime(2026, 7, 10, 10, 0, 0), EstadoConsulta.Pendiente);
        var reglas = Fechas.Agenda().Reglas;
        using var primerUsuario = _base.CrearContexto();
        using var segundoUsuario = _base.CrearContexto();
        var vistaPrimero = await primerUsuario.Consultas.SingleAsync(c => c.Id == consulta.Id);
        var vistaSegundo = await segundoUsuario.Consultas.SingleAsync(c => c.Id == consulta.Id);

        vistaPrimero.CambiarEstado(EstadoConsulta.Cancelado, Fechas.AhoraLocal, reglas);
        await primerUsuario.SaveChangesAsync();
        vistaSegundo.CambiarEstado(EstadoConsulta.Confirmado, Fechas.AhoraLocal, reglas);
        var guardarSegundo = () => segundoUsuario.SaveChangesAsync();

        await guardarSegundo.Should().ThrowAsync<DbUpdateConcurrencyException>();
        using var verificacion = _base.CrearContexto();
        verificacion.Consultas.Single(c => c.Id == consulta.Id).Estado.Should().Be(EstadoConsulta.Cancelado);
    }

    [Fact]
    public async Task Cambiar_estado_de_una_consulta_inexistente_devuelve_no_encontrada()
    {
        using var contexto = _base.CrearContexto();

        var accion = () => CrearServicio(contexto).CambiarEstadoAsync(9999, EstadoConsulta.Cancelado, CancellationToken.None);

        (await accion.Should().ThrowAsync<NegocioException>()).Which.Error.Tipo.Should().Be(TipoError.NoEncontrado);
    }

    public void Dispose() => _base.Dispose();
}
