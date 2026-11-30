using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConsultasPlan.Data.Migrations
{
    public partial class SeguridadEIntegridad : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Consultas_Afiliados_AfiliadoId",
                table: "Consultas");

            migrationBuilder.DropIndex(
                name: "IX_Consultas_AfiliadoId",
                table: "Consultas");

            migrationBuilder.DropIndex(
                name: "IX_Consultas_ProfesionalId",
                table: "Consultas");

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NombreUsuario = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false, collation: "NOCASE"),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    Rol = table.Column<string>(type: "TEXT", nullable: false),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Consultas_AfiliadoId_FechaHora",
                table: "Consultas",
                columns: new[] { "AfiliadoId", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_Consultas_ProfesionalId_FechaHora",
                table: "Consultas",
                columns: new[] { "ProfesionalId", "FechaHora" },
                unique: true,
                filter: "\"Estado\" <> 'Cancelado'");

            migrationBuilder.CreateIndex(
                name: "IX_Afiliados_DNI",
                table: "Afiliados",
                column: "DNI",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_NombreUsuario",
                table: "Usuarios",
                column: "NombreUsuario",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Consultas_Afiliados_AfiliadoId",
                table: "Consultas",
                column: "AfiliadoId",
                principalTable: "Afiliados",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Consultas_Afiliados_AfiliadoId",
                table: "Consultas");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Consultas_AfiliadoId_FechaHora",
                table: "Consultas");

            migrationBuilder.DropIndex(
                name: "IX_Consultas_ProfesionalId_FechaHora",
                table: "Consultas");

            migrationBuilder.DropIndex(
                name: "IX_Afiliados_DNI",
                table: "Afiliados");

            migrationBuilder.CreateIndex(
                name: "IX_Consultas_AfiliadoId",
                table: "Consultas",
                column: "AfiliadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Consultas_ProfesionalId",
                table: "Consultas",
                column: "ProfesionalId");

            migrationBuilder.AddForeignKey(
                name: "FK_Consultas_Afiliados_AfiliadoId",
                table: "Consultas",
                column: "AfiliadoId",
                principalTable: "Afiliados",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
