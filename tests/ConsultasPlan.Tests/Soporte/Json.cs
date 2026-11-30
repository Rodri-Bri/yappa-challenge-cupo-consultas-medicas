using System.Text.Json;
using System.Text.Json.Serialization;

namespace ConsultasPlan.Tests.Soporte;

public static class Json
{
    public static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
