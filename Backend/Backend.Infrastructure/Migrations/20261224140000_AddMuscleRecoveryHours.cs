using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261224140000_AddMuscleRecoveryHours")]
    public partial class AddMuscleRecoveryHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE ""Muscles"" ADD COLUMN IF NOT EXISTS ""RecoveryHoursMin"" integer NOT NULL DEFAULT 48;");
            migrationBuilder.Sql(@"ALTER TABLE ""Muscles"" ADD COLUMN IF NOT EXISTS ""RecoveryHoursMax"" integer NOT NULL DEFAULT 72;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "RecoveryHoursMin", table: "Muscles");
            migrationBuilder.DropColumn(name: "RecoveryHoursMax", table: "Muscles");
        }
    }
}
