using ConsultasPlan.Contracts.Afiliados;
using ConsultasPlan.Validators;

namespace ConsultasPlan.Tests.Validaciones;

public class AfiliadoRequestValidatorTests
{
    private readonly AfiliadoRequestValidator _validador = new();

    private static AfiliadoRequest Valido() => new("María José O'Connor", "30123456", "maria.oconnor@example.com", "1145678901");

    private IEnumerable<string> ErroresDe(AfiliadoRequest request) =>
        _validador.Validate(request).Errors.Select(e => e.PropertyName).Distinct();

    [Fact]
    public void Acepta_un_afiliado_valido()
    {
        _validador.Validate(Valido()).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Al")]
    [InlineData("Juan123")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("Juan; DROP TABLE Afiliados")]
    public void Rechaza_nombres_invalidos(string nombre)
    {
        ErroresDe(Valido() with { NombreCompleto = nombre }).Should().Equal(nameof(AfiliadoRequest.NombreCompleto));
    }

    [Fact]
    public void Rechaza_nombres_demasiado_largos()
    {
        ErroresDe(Valido() with { NombreCompleto = new string('a', 121) }).Should().Equal(nameof(AfiliadoRequest.NombreCompleto));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123456")]
    [InlineData("123456789")]
    [InlineData("30.123.456")]
    [InlineData("30123A56")]
    public void Rechaza_dni_invalidos(string dni)
    {
        ErroresDe(Valido() with { Dni = dni }).Should().Equal(nameof(AfiliadoRequest.Dni));
    }

    [Theory]
    [InlineData("")]
    [InlineData("sin-arroba.com")]
    [InlineData("a@b")]
    [InlineData("a@b.c")]
    [InlineData("nombre @dominio.com")]
    public void Rechaza_emails_invalidos(string email)
    {
        ErroresDe(Valido() with { Email = email }).Should().Equal(nameof(AfiliadoRequest.Email));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("11-4567-8901")]
    [InlineData("1234567890123456")]
    public void Rechaza_telefonos_invalidos(string telefono)
    {
        ErroresDe(Valido() with { Telefono = telefono }).Should().Equal(nameof(AfiliadoRequest.Telefono));
    }

    [Fact]
    public void Acepta_telefono_con_prefijo_internacional()
    {
        _validador.Validate(Valido() with { Telefono = "+5491145678901" }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Informa_todos_los_campos_obligatorios_faltantes()
    {
        ErroresDe(new AfiliadoRequest(null!, null!, null!, null!))
            .Should().BeEquivalentTo(nameof(AfiliadoRequest.NombreCompleto), nameof(AfiliadoRequest.Dni),
                nameof(AfiliadoRequest.Email), nameof(AfiliadoRequest.Telefono));
    }
}
