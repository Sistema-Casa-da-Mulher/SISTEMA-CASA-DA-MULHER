using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CasaMulher.Api.Migrations
{
    /// <inheritdoc />
    public partial class AnexosRecepcao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "ProntuarioSocialId",
                table: "AnexosSociais",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<int>(
                name: "AssistidaId",
                table: "AnexosSociais",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnexosSociais_AssistidaId",
                table: "AnexosSociais",
                column: "AssistidaId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnexosSociais_Vinculo",
                table: "AnexosSociais",
                sql: "(\"ProntuarioSocialId\" IS NOT NULL AND \"AssistidaId\" IS NULL) OR (\"ProntuarioSocialId\" IS NULL AND \"AtendimentoSocialId\" IS NULL AND \"AssistidaId\" IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_AnexosSociais_Assistidas_AssistidaId",
                table: "AnexosSociais",
                column: "AssistidaId",
                principalTable: "Assistidas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM "AnexosSociaisConteudos"
                WHERE "AnexoSocialId" IN (SELECT "Id" FROM "AnexosSociais" WHERE "AssistidaId" IS NOT NULL);
                """);
            migrationBuilder.Sql("""DELETE FROM "AnexosSociais" WHERE "AssistidaId" IS NOT NULL;""");

            migrationBuilder.DropForeignKey(
                name: "FK_AnexosSociais_Assistidas_AssistidaId",
                table: "AnexosSociais");

            migrationBuilder.DropIndex(
                name: "IX_AnexosSociais_AssistidaId",
                table: "AnexosSociais");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnexosSociais_Vinculo",
                table: "AnexosSociais");

            migrationBuilder.DropColumn(
                name: "AssistidaId",
                table: "AnexosSociais");

            migrationBuilder.AlterColumn<int>(
                name: "ProntuarioSocialId",
                table: "AnexosSociais",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
