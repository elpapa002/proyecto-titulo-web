using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using CompraVenta.Api.Data;

#nullable disable

namespace CompraVenta.Api.Migrations
{
    // la cotizacion tambien se puede pedir por una talla o color, y el nombre del detalle la incluye
    [DbContext(typeof(AppDbContext))]
    [Migration("20261124000000_CotizacionVariantes")]
    public partial class CotizacionVariantes : Migration
    {
        // agranda el nombre del detalle de 100 a 150 caracteres
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "nombre",
                table: "detalle_cotizacion",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);
        }

        // lo deja otra vez en 100
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "nombre",
                table: "detalle_cotizacion",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);
        }
    }
}
