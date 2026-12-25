using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261224130000_AddSkeletonReadyAndLoadPercent")]
    public partial class AddSkeletonReadyAndLoadPercent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE ""AiPlans"" ADD COLUMN IF NOT EXISTS ""SkeletonWeeksJson"" jsonb;");
            migrationBuilder.Sql(@"ALTER TABLE ""WeekPlans"" ADD COLUMN IF NOT EXISTS ""LoadPercent"" integer NOT NULL DEFAULT 50;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "SkeletonWeeksJson", table: "AiPlans");
            migrationBuilder.DropColumn(name: "LoadPercent", table: "WeekPlans");
        }
    }
}
