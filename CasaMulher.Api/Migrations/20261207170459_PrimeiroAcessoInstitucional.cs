using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CasaMulher.Api.Migrations
{
    /// <inheritdoc />
    public partial class PrimeiroAcessoInstitucional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AdministradoraDaInstalacao",
                table: "AspNetUsers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CodigosInstalacao",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    Hash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    ExpiraEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Recuperacao = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigosInstalacao", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_AdministradoraDaInstalacao",
                table: "AspNetUsers",
                column: "AdministradoraDaInstalacao",
                unique: true,
                filter: "\"AdministradoraDaInstalacao\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CodigosInstalacao");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_AdministradoraDaInstalacao",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "AdministradoraDaInstalacao",
                table: "AspNetUsers");
        }
    }
}
