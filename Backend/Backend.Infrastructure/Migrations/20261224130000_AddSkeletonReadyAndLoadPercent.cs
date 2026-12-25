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
            // Add SkeletonWeeksJson to AiPlans
            migrationBuilder.AddColumn<string>(
                name: "SkeletonWeeksJson",
                table: "AiPlans",
                type: "jsonb",
                nullable: true);

            // Add LoadPercent to WeekPlans (default 50)
            migrationBuilder.AddColumn<int>(
                name: "LoadPercent",
                table: "WeekPlans",
                type: "integer",
                nullable: false,
                defaultValue: 50);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "SkeletonWeeksJson", table: "AiPlans");
            migrationBuilder.DropColumn(name: "LoadPercent", table: "WeekPlans");
        }
    }
}
