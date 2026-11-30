using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConsultasPlan.Data.Configuraciones;

public sealed class ConsultaConfiguracion : IEntityTypeConfiguration<Consulta>
{
    public void Configure(EntityTypeBuilder<Consulta> builder)
    {
        builder.Property(c => c.Estado).HasConversion<string>().IsConcurrencyToken();
        builder.Property(c => c.Modalidad).HasConversion<string>();
        builder.Property(c => c.FechaCreacion).HasConversion(ConversionesDeFecha.Utc);

        builder.HasOne(c => c.Afiliado)
            .WithMany()
            .HasForeignKey(c => c.AfiliadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.AfiliadoId, c.FechaHora });

        builder.HasIndex(c => new { c.ProfesionalId, c.FechaHora })
            .IsUnique()
            .HasFilter($"\"Estado\" <> '{nameof(EstadoConsulta.Cancelado)}'");
    }
}
