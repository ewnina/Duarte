using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PrestamoEspecial.Migrations
{
    /// <inheritdoc />
    public partial class AgregarConfiguracion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Configuraciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Empresa = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Rnc = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Direccion = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                    Telefono = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Ciudad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Representante = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    RepresentanteCedula = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    MonedaSimbolo = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    MonedaNombre = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Impresora = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Columnas = table.Column<int>(type: "INTEGER", nullable: false),
                    CortarPapel = table.Column<bool>(type: "INTEGER", nullable: false),
                    LineasFinales = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Configuraciones", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Configuraciones");
        }
    }
}
