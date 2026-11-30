using ConsultasPlan.Common;

namespace ConsultasPlan.Tests.Dominio;

public class TextoNormalizadoTests
{
    [Theory]
    [InlineData("Nutrición", "NUTRICION")]
    [InlineData("  clínica médica ", "CLINICA MEDICA")]
    [InlineData("Pediatría", "PEDIATRIA")]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    public void Normaliza_quitando_tildes_espacios_y_mayusculas(string? texto, string esperado)
    {
        TextoNormalizado.Normalizar(texto).Should().Be(esperado);
    }

    [Fact]
    public void Colapsa_espacios_internos()
    {
        TextoNormalizado.ColapsarEspacios("  Juan   Pérez  ").Should().Be("Juan Pérez");
    }
}
