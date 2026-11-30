using ConsultasPlan.Models;
using ConsultasPlan.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ConsultasPlan.Data.Configuraciones;

public sealed class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.Property(u => u.NombreUsuario)
            .HasMaxLength(ReglasCredenciales.LargoMaximoNombreUsuario)
            .UseCollation("NOCASE");
        builder.HasIndex(u => u.NombreUsuario).IsUnique();
        builder.Property(u => u.FechaCreacion).HasConversion(ConversionesDeFecha.Utc);
    }
}
