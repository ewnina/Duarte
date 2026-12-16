using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PrestamoEspecial.Migrations
{
    /// <inheritdoc />
    public partial class AgregarPlantillaPagare : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PagareNotario",
                table: "Configuraciones",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PagareTestigos",
                table: "Configuraciones",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "PagareTexto",
                table: "Configuraciones",
                type: "TEXT",
                maxLength: 20000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PagareTitulo",
                table: "Configuraciones",
                type: "TEXT",
                maxLength: 60,
                nullable: false,
                defaultValue: "PAGARÉ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PagareNotario",
                table: "Configuraciones");

            migrationBuilder.DropColumn(
                name: "PagareTestigos",
                table: "Configuraciones");

            migrationBuilder.DropColumn(
                name: "PagareTexto",
                table: "Configuraciones");

            migrationBuilder.DropColumn(
                name: "PagareTitulo",
                table: "Configuraciones");
        }
    }
}
