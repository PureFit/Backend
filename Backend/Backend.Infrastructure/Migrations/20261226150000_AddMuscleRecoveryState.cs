using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261226150000_AddMuscleRecoveryState")]
    public partial class AddMuscleRecoveryState : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MuscleRecoveryStates",
                columns: table => new
                {
                    UserId   = table.Column<Guid>(type: "uuid", nullable: false),
                    MuscleId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Fatigue          = table.Column<float>(type: "real", nullable: false),
                    WorkoutEndedAt   = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FullRecoveryHours = table.Column<float>(type: "real", nullable: false),
                    AiApproximate    = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CalculatedAt     = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MuscleRecoveryStates", x => new { x.UserId, x.MuscleId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_MuscleRecoveryStates_UserId",
                table: "MuscleRecoveryStates",
                column: "UserId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "MuscleRecoveryStates");
        }
    }
}
