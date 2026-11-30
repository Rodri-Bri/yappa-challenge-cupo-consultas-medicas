using System.ComponentModel.DataAnnotations;

namespace ConsultasPlan.Configuration;

public sealed class LimiteLoginOptions
{
    public const string Seccion = "LimiteLogin";
    public const string NombrePolitica = "login";

    [Range(1, 100)]
    public int IntentosPorVentana { get; init; }

    [Range(1, 3600)]
    public int VentanaSegundos { get; init; }

    [Range(1, 20)]
    public int IntentosFallidosPorUsuario { get; init; }

    [Range(1, 1440)]
    public int MinutosBloqueoUsuario { get; init; }
}
