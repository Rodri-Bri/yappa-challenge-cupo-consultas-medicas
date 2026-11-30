using ConsultasPlan.Configuration;
using ConsultasPlan.Logging;
using ConsultasPlan.Models;
using ConsultasPlan.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Options;

namespace ConsultasPlan.Data;

public sealed class InicializadorBaseDeDatos(
    AppDbContext db,
    IOptions<PersistenciaOptions> persistencia,
    IOptions<UsuariosInicialesOptions> usuariosIniciales,
    IPasswordHasher<Usuario> hasher,
    IRelojNegocio reloj,
    ILogger<InicializadorBaseDeDatos> logger)
{
    public const string MigracionBase = "20261130141131_EsquemaInicial";
    private const string TablaLegada = "Afiliados";

    public async Task InicializarAsync(CancellationToken ct)
    {
        await RegistrarBaseLegadaAsync(ct);
        await db.Database.MigrateAsync(ct);

        if (persistencia.Value.CargarDatosDemo == true && DbSeeder.Seed(db, reloj.AhoraLocal, reloj.AhoraUtc))
        {
            Log.DatosDemoCargados(logger);
        }

        await CrearUsuariosInicialesAsync(ct);
    }

    private async Task RegistrarBaseLegadaAsync(CancellationToken ct)
    {
        if (!await ExisteTablaAsync(TablaLegada, ct) || await ExisteTablaAsync(HistoryRepository.DefaultTableName, ct))
        {
            return;
        }

        var historial = db.GetService<IHistoryRepository>();
        await db.Database.ExecuteSqlRawAsync(historial.GetCreateScript(), ct);
        await db.Database.ExecuteSqlRawAsync(
            historial.GetInsertScript(new HistoryRow(MigracionBase, ProductInfo.GetVersion())), ct);
        Log.BaseLegadaRegistrada(logger, MigracionBase);
    }

    private async Task<bool> ExisteTablaAsync(string tabla, CancellationToken ct)
    {
        var cantidad = await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS \"Value\" FROM sqlite_master WHERE type = 'table' AND name = {tabla}")
            .SingleAsync(ct);
        return cantidad > 0;
    }

    private async Task CrearUsuariosInicialesAsync(CancellationToken ct)
    {
        if (await db.Usuarios.AnyAsync(ct))
        {
            return;
        }

        var configurados = usuariosIniciales.Value.Usuarios;
        if (configurados.Count == 0)
        {
            throw new InvalidOperationException(
                $"No hay usuarios en la base y no se configuró la sección '{UsuariosInicialesOptions.Seccion}'. " +
                "Configurala con variables de entorno o user-secrets antes de iniciar la aplicación.");
        }

        foreach (var configurado in configurados)
        {
            var usuario = new Usuario
            {
                NombreUsuario = configurado.NombreUsuario,
                Rol = configurado.Rol,
                Activo = true,
                FechaCreacion = reloj.AhoraUtc
            };
            usuario.PasswordHash = hasher.HashPassword(usuario, configurado.Password);
            db.Usuarios.Add(usuario);
        }

        await db.SaveChangesAsync(ct);
        Log.UsuariosInicialesCreados(logger, configurados.Count);
    }
}
