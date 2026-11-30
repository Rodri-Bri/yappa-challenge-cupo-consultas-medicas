using ConsultasPlan.Contracts.Consultas;
using ConsultasPlan.Models;
using ConsultasPlan.Tests.Soporte;
using ConsultasPlan.Validators;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Tests.Validaciones;

public class CrearConsultaRequestValidatorTests
{
    private readonly CrearConsultaRequestValidator _validador =
        new(Fechas.RelojNegocio(), Options.Create(Fechas.Agenda()));

    private static CrearConsultaRequest Valida() =>
        new(1, 4, ModalidadConsulta.Presencial, Fechas.AhoraLocal.AddDays(3), "Control nutricional");

    private IEnumerable<string> ErroresDe(CrearConsultaRequest request) =>
        _validador.Validate(request).Errors.Select(e => e.PropertyName).Distinct();

    [Fact]
    public void Acepta_una_solicitud_valida()
    {
        _validador.Validate(Valida()).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Rechaza_identificadores_no_positivos(int id)
    {
        ErroresDe(Valida() with { AfiliadoId = id, ProfesionalId = id })
            .Should().BeEquivalentTo(nameof(CrearConsultaRequest.AfiliadoId), nameof(CrearConsultaRequest.ProfesionalId));
    }

    [Fact]
    public void Rechaza_modalidad_faltante_o_fuera_del_enum()
    {
        ErroresDe(Valida() with { Modalidad = null }).Should().Equal(nameof(CrearConsultaRequest.Modalidad));
        ErroresDe(Valida() with { Modalidad = (ModalidadConsulta)99 }).Should().Equal(nameof(CrearConsultaRequest.Modalidad));
    }

    [Fact]
    public void Rechaza_fechas_pasadas_o_del_momento_actual()
    {
        ErroresDe(Valida() with { FechaHora = Fechas.AhoraLocal }).Should().Equal(nameof(CrearConsultaRequest.FechaHora));
        ErroresDe(Valida() with { FechaHora = Fechas.AhoraLocal.AddDays(-1) }).Should().Equal(nameof(CrearConsultaRequest.FechaHora));
    }

    [Fact]
    public void Interpreta_las_fechas_utc_en_la_zona_horaria_del_negocio()
    {
        var dentroDeDiezMinutosUtc = Fechas.AhoraUtc.UtcDateTime.AddMinutes(10);

        _validador.Validate(Valida() with { FechaHora = dentroDeDiezMinutosUtc }).IsValid.Should().BeTrue();
        _validador.Validate(Valida() with { FechaHora = Fechas.AhoraUtc.UtcDateTime.AddMinutes(-10) }).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Rechaza_fechas_con_mas_de_un_anio_de_anticipacion()
    {
        ErroresDe(Valida() with { FechaHora = Fechas.AhoraLocal.AddDays(366) }).Should().Equal(nameof(CrearConsultaRequest.FechaHora));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ab")]
    [InlineData("texto\u0000oculto")]
    public void Rechaza_motivos_invalidos(string motivo)
    {
        ErroresDe(Valida() with { Motivo = motivo }).Should().Equal(nameof(CrearConsultaRequest.Motivo));
    }

    [Fact]
    public void Rechaza_motivos_demasiado_largos()
    {
        ErroresDe(Valida() with { Motivo = new string('x', 501) }).Should().Equal(nameof(CrearConsultaRequest.Motivo));
    }
}
