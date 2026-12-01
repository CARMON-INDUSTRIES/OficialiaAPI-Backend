using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OficialiaCrudAPI.Data;

#nullable disable

namespace OficialiaCrudAPI.Migrations
{
    [DbContext(typeof(AppDataDbContext))]
    [Migration("20261127180000_CreadorCorrespondencia")]
    public class CreadorCorrespondencia : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>("CreadorId", "Correspondencia", type: "nvarchar(450)", maxLength: 450, nullable: true);
            migrationBuilder.AddColumn<string>("CreadorNombre", "Correspondencia", type: "nvarchar(256)", maxLength: 256, nullable: true);
            migrationBuilder.AddColumn<string>("CreadorArea", "Correspondencia", type: "nvarchar(250)", maxLength: 250, nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn("CreadorId", "Correspondencia");
            migrationBuilder.DropColumn("CreadorNombre", "Correspondencia");
            migrationBuilder.DropColumn("CreadorArea", "Correspondencia");
        }
    }
}
