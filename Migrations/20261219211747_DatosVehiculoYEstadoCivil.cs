using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PrestamoEspecial.Migrations
{
    /// <inheritdoc />
    public partial class DatosVehiculoYEstadoCivil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EstadoCivil",
                table: "Clientes",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehiculoAnio",
                table: "Clientes",
                type: "TEXT",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehiculoChasis",
                table: "Clientes",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehiculoColor",
                table: "Clientes",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehiculoMarca",
                table: "Clientes",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehiculoMatricula",
                table: "Clientes",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehiculoModelo",
                table: "Clientes",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehiculoPlaca",
                table: "Clientes",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VehiculoTipo",
                table: "Clientes",
                type: "TEXT",
                maxLength: 60,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EstadoCivil",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "VehiculoAnio",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "VehiculoChasis",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "VehiculoColor",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "VehiculoMarca",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "VehiculoMatricula",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "VehiculoModelo",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "VehiculoPlaca",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "VehiculoTipo",
                table: "Clientes");
        }
    }
}
