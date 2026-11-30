using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConsultasPlan.Data.Configuraciones;

public sealed class AfiliadoConfiguracion : IEntityTypeConfiguration<Afiliado>
{
    public void Configure(EntityTypeBuilder<Afiliado> builder)
    {
        builder.Property(a => a.CreatedAt).HasColumnName("createdAt").HasConversion(ConversionesDeFecha.Utc);
        builder.Property(a => a.IsActive).HasColumnName("isActive");
        builder.HasIndex(a => a.DNI).IsUnique();
    }
}
