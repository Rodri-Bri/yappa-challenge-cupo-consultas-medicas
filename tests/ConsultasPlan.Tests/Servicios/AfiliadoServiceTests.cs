using ConsultasPlan.Common;
using ConsultasPlan.Configuration;
using ConsultasPlan.Contracts.Afiliados;
using ConsultasPlan.Models;
using ConsultasPlan.Services;
using ConsultasPlan.Tests.Soporte;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Tests.Servicios;

public sealed class AfiliadoServiceTests : IDisposable
{
    private readonly BaseDePrueba _base = new();

    private static readonly CupoConsultasOptions Cupos = new()
    {
        Reglas = [new ReglaCupoOptions { Especialidad = "Nutrición", Modalidad = ModalidadConsulta.Presencial, MaximoAnual = 6, MaximoMensual = 1 }]
    };

    private static AfiliadoService CrearServicio(Data.AppDbContext contexto) =>
        new(contexto,
            new CupoConsultasService(contexto, Options.Create(Cupos), Fechas.RelojNegocio()),
            Fechas.RelojNegocio(),
            NullLogger<AfiliadoService>.Instance);

    private async Task<T> ConServicio<T>(Func<AfiliadoService, Task<T>> accion)
    {
        using var contexto = _base.CrearContexto();
        return await accion(CrearServicio(contexto));
    }

    private static AfiliadoRequest Solicitud(string dni) =>
        new("  Lucía   Fernández ", $" {dni} ", " Lucia.Fernandez@Example.com ", "1145678901");

    [Fact]
    public async Task Crea_el_afiliado_normalizando_datos_y_asignando_los_campos_de_sistema()
    {
        var creado = await ConServicio(s => s.CrearAsync(Solicitud("40111222"), CancellationToken.None));

        creado.NombreCompleto.Should().Be("Lucía Fernández");
        creado.Dni.Should().Be("40111222");
        creado.Email.Should().Be("lucia.fernandez@example.com");
        creado.Plan.Should().Be(PlanesCobertura.Integral);
        creado.Bloqueado.Should().BeFalse();
        creado.FechaAlta.Should().Be(Fechas.AhoraUtc.UtcDateTime);
        creado.CuposDelAnio.Should().ContainSingle().Which.Utilizadas.Should().Be(0);
    }

    [Fact]
    public async Task Rechaza_dni_duplicado_al_crear_y_al_editar()
    {
        var existente = _base.AgregarAfiliado("40111223");
        var otro = _base.AgregarAfiliado("40111224");

        var crear = () => ConServicio(s => s.CrearAsync(Solicitud(existente.DNI), CancellationToken.None));
        var editar = () => ConServicio(s => s.ActualizarAsync(otro.Id, Solicitud(existente.DNI), CancellationToken.None));

        (await crear.Should().ThrowAsync<NegocioException>()).Which.Error.Codigo.Should().Be(CodigosError.DniDuplicado);
        (await editar.Should().ThrowAsync<NegocioException>()).Which.Error.Codigo.Should().Be(CodigosError.DniDuplicado);
    }

    [Fact]
    public async Task Permite_editar_conservando_el_mismo_dni()
    {
        var afiliado = _base.AgregarAfiliado("40111225");

        var editado = await ConServicio(s => s.ActualizarAsync(afiliado.Id, Solicitud("40111225"), CancellationToken.None));

        editado.NombreCompleto.Should().Be("Lucía Fernández");
    }

    [Fact]
    public async Task La_baja_es_logica_y_conserva_el_historial_de_consultas()
    {
        var afiliado = _base.AgregarAfiliado("40111226");
        var consulta = _base.AgregarConsulta(afiliado, _base.Nutricionista, new DateTime(2026, 3, 10, 10, 0, 0));

        await ConServicio(async s => { await s.DarDeBajaAsync(afiliado.Id, CancellationToken.None); return true; });

        using var contexto = _base.CrearContexto();
        contexto.Afiliados.Single(a => a.Id == afiliado.Id).IsActive.Should().BeFalse();
        contexto.Consultas.Single(c => c.Id == consulta.Id).AfiliadoId.Should().Be(afiliado.Id);
        var listado = await CrearServicio(contexto).ListarAsync(CancellationToken.None);
        listado.Should().NotContain(a => a.Id == afiliado.Id);
    }

    [Fact]
    public async Task No_da_de_baja_un_afiliado_con_consultas_futuras_activas()
    {
        var afiliado = _base.AgregarAfiliado("40111227");
        _base.AgregarConsulta(afiliado, _base.Clinico, new DateTime(2026, 9, 1, 10, 0, 0), EstadoConsulta.Confirmado);

        var accion = () => ConServicio(async s => { await s.DarDeBajaAsync(afiliado.Id, CancellationToken.None); return true; });

        (await accion.Should().ThrowAsync<NegocioException>()).Which.Error.Codigo.Should().Be(CodigosError.AfiliadoConConsultasActivas);
    }

    [Fact]
    public async Task Informa_el_cupo_utilizado_del_anio_pedido()
    {
        var afiliado = _base.AgregarAfiliado("40111228");
        _base.AgregarConsulta(afiliado, _base.Nutricionista, new DateTime(2025, 4, 10, 10, 0, 0));
        _base.AgregarConsulta(afiliado, _base.Nutricionista, new DateTime(2026, 2, 10, 10, 0, 0));
        _base.AgregarConsulta(afiliado, _base.OtraNutricionista, new DateTime(2026, 3, 10, 10, 0, 0), EstadoConsulta.Inasistencia);
        _base.AgregarConsulta(afiliado, _base.Nutricionista, new DateTime(2026, 4, 10, 10, 0, 0), EstadoConsulta.Cancelado);

        var cupos2026 = await ConServicio(s => s.ObtenerCuposAsync(afiliado.Id, null, CancellationToken.None));
        var cupos2025 = await ConServicio(s => s.ObtenerCuposAsync(afiliado.Id, 2025, CancellationToken.None));

        cupos2026.Single().Utilizadas.Should().Be(2);
        cupos2026.Single().MesesUtilizados.Should().Equal(2, 3);
        cupos2025.Single().Utilizadas.Should().Be(1);
    }

    [Fact]
    public async Task Un_afiliado_dado_de_baja_no_se_puede_volver_a_crear_pero_si_reactivar_conservando_su_historial()
    {
        var afiliado = _base.AgregarAfiliado("40111230", activo: false);
        _base.AgregarConsulta(afiliado, _base.Nutricionista, new DateTime(2026, 2, 10, 10, 0, 0));

        var crear = () => ConServicio(s => s.CrearAsync(Solicitud(afiliado.DNI), CancellationToken.None));
        (await crear.Should().ThrowAsync<NegocioException>()).Which.Error.Codigo.Should().Be(CodigosError.DniDeAfiliadoDadoDeBaja);

        var reactivado = await ConServicio(s => s.ReactivarAsync(new ReactivarAfiliadoRequest(afiliado.DNI), CancellationToken.None));

        reactivado.Id.Should().Be(afiliado.Id);
        reactivado.CuposDelAnio.Single().Utilizadas.Should().Be(1);
        var reactivarDeNuevo = () => ConServicio(s => s.ReactivarAsync(new ReactivarAfiliadoRequest(afiliado.DNI), CancellationToken.None));
        (await reactivarDeNuevo.Should().ThrowAsync<NegocioException>()).Which.Error.Codigo.Should().Be(CodigosError.AfiliadoYaActivo);
    }

    [Fact]
    public async Task Las_fechas_de_auditoria_se_leen_como_utc()
    {
        var afiliado = _base.AgregarAfiliado("40111231");

        var leido = await ConServicio(s => s.ObtenerAsync(afiliado.Id, CancellationToken.None));

        leido.FechaAlta.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task Un_afiliado_dado_de_baja_no_se_encuentra()
    {
        var afiliado = _base.AgregarAfiliado("40111229", activo: false);

        var accion = () => ConServicio(s => s.ObtenerAsync(afiliado.Id, CancellationToken.None));

        (await accion.Should().ThrowAsync<NegocioException>()).Which.Error.Tipo.Should().Be(TipoError.NoEncontrado);
    }

    public void Dispose() => _base.Dispose();
}
