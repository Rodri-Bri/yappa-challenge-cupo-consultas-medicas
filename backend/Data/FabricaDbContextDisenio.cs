using ConsultasPlan.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ConsultasPlan.Data;

public sealed class FabricaDbContextDisenio : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var configuracion = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddEnvironmentVariables()
            .Build();

        var persistencia = configuracion.ObtenerOpcionesValidadas<PersistenciaOptions>(PersistenciaOptions.Seccion);
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(persistencia.CadenaConexion).Options;
        return new AppDbContext(opciones);
    }
}
