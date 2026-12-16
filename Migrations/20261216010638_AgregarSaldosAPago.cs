using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PrestamoEspecial.Migrations
{
    /// <inheritdoc />
    public partial class AgregarSaldosAPago : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "InteresPendienteDespues",
                table: "Pagos",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SaldoCapitalDespues",
                table: "Pagos",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InteresPendienteDespues",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "SaldoCapitalDespues",
                table: "Pagos");
        }
    }
}
