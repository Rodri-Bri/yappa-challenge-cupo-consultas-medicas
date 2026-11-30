using ConsultasPlan.Common;
using ConsultasPlan.Configuration;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Security;

public interface IControlIntentosLogin
{
    bool EstaBloqueado(string nombreUsuario);
    void RegistrarFallo(string nombreUsuario);
    void Reiniciar(string nombreUsuario);
}

public sealed class ControlIntentosLogin(IMemoryCache cache, IOptions<LimiteLoginOptions> opciones, TimeProvider reloj) : IControlIntentosLogin
{
    private const string PrefijoClave = "intentos-login:";

    private sealed record Intentos(int Fallidos, DateTimeOffset VenceEn);

    public bool EstaBloqueado(string nombreUsuario) =>
        cache.TryGetValue(Clave(nombreUsuario), out Intentos? intentos)
        && intentos is not null
        && intentos.VenceEn > reloj.GetUtcNow()
        && intentos.Fallidos >= opciones.Value.IntentosFallidosPorUsuario;

    public void RegistrarFallo(string nombreUsuario)
    {
        var clave = Clave(nombreUsuario);
        var ahora = reloj.GetUtcNow();
        var vigentes = cache.TryGetValue(clave, out Intentos? previos) && previos is not null && previos.VenceEn > ahora
            ? previos.Fallidos
            : 0;
        var duracion = TimeSpan.FromMinutes(opciones.Value.MinutosBloqueoUsuario);
        cache.Set(clave, new Intentos(vigentes + 1, ahora.Add(duracion)), duracion);
    }

    public void Reiniciar(string nombreUsuario) => cache.Remove(Clave(nombreUsuario));

    private static string Clave(string nombreUsuario) => PrefijoClave + TextoNormalizado.Normalizar(nombreUsuario);
}
