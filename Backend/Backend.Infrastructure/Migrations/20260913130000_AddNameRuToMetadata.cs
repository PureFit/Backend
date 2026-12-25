using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20260913130000_AddNameRuToMetadata")]
    public partial class AddNameRuToMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE ""BodyParts"" ADD COLUMN IF NOT EXISTS ""NameRu"" text;");
            migrationBuilder.Sql(@"ALTER TABLE ""Muscles"" ADD COLUMN IF NOT EXISTS ""NameRu"" text;");
            migrationBuilder.Sql(@"ALTER TABLE ""Equipments"" ADD COLUMN IF NOT EXISTS ""NameRu"" text;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "NameRu", table: "BodyParts");
            migrationBuilder.DropColumn(name: "NameRu", table: "Muscles");
            migrationBuilder.DropColumn(name: "NameRu", table: "Equipments");
        }
    }
}
