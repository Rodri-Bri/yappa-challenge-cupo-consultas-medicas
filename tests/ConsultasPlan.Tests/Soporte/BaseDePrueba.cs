using ConsultasPlan.Data;
using ConsultasPlan.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Tests.Soporte;

public sealed class BaseDePrueba : IDisposable
{
    private const string Nutricion = "Nutrición";
    private readonly SqliteConnection _conexion;

    public BaseDePrueba()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        using var contexto = CrearContexto();
        contexto.Database.Migrate();
        Sembrar(contexto);
    }

    public Profesional Nutricionista { get; private set; } = null!;
    public Profesional OtraNutricionista { get; private set; } = null!;
    public Profesional Clinico { get; private set; } = null!;

    public AppDbContext CrearContexto() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion).Options);

    public Afiliado AgregarAfiliado(string dni, bool bloqueado = false, bool activo = true)
    {
        using var contexto = CrearContexto();
        var afiliado = new Afiliado
        {
            NombreCompleto = $"Afiliado {dni}",
            DNI = dni,
            Email = $"afiliado{dni}@example.com",
            Telefono = "1145678901",
            Bloqueado = bloqueado,
            IsActive = activo,
            CreatedAt = Fechas.AhoraUtc.UtcDateTime
        };
        contexto.Afiliados.Add(afiliado);
        contexto.SaveChanges();
        return afiliado;
    }

    public Consulta AgregarConsulta(
        Afiliado afiliado, Profesional profesional, DateTime fecha,
        EstadoConsulta estado = EstadoConsulta.Atendido,
        ModalidadConsulta modalidad = ModalidadConsulta.Presencial)
    {
        using var contexto = CrearContexto();
        var consulta = new Consulta
        {
            AfiliadoId = afiliado.Id,
            ProfesionalId = profesional.Id,
            FechaHora = fecha,
            Estado = estado,
            Modalidad = modalidad,
            FechaCreacion = Fechas.AhoraUtc.UtcDateTime,
            Motivo = "Seguimiento"
        };
        contexto.Consultas.Add(consulta);
        contexto.SaveChanges();
        return consulta;
    }

    private void Sembrar(AppDbContext contexto)
    {
        var sede = new Sede { Nombre = "Central", Direccion = "Calle 123" };
        contexto.Sedes.Add(sede);
        contexto.SaveChanges();

        Nutricionista = new Profesional { NombreCompleto = "Lic. Ana Paz", Especialidad = Nutricion, SedeId = sede.Id };
        OtraNutricionista = new Profesional { NombreCompleto = "Lic. Juan Gil", Especialidad = "nutricion", SedeId = sede.Id };
        Clinico = new Profesional { NombreCompleto = "Dr. Luis Sol", Especialidad = "Clínica Médica", SedeId = sede.Id };
        contexto.Profesionales.AddRange(Nutricionista, OtraNutricionista, Clinico);
        contexto.SaveChanges();
    }

    public void Dispose() => _conexion.Dispose();
}
