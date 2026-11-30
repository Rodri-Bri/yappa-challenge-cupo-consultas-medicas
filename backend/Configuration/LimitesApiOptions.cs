using System.ComponentModel.DataAnnotations;

namespace ConsultasPlan.Configuration;

public sealed class LimitesApiOptions
{
    public const string Seccion = "LimitesApi";

    [Range(1024, 10_485_760)]
    public long TamanioMaximoCuerpoBytes { get; init; }
}
