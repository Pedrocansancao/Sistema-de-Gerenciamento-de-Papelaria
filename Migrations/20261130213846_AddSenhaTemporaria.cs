using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Papelaria.Migrations
{
    /// <inheritdoc />
    public partial class AddSenhaTemporaria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SenhaTemporariaExpiraEm",
                table: "Usuarios",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SenhaTemporariaHash",
                table: "Usuarios",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SenhaTemporariaExpiraEm",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "SenhaTemporariaHash",
                table: "Usuarios");
        }
    }
}
