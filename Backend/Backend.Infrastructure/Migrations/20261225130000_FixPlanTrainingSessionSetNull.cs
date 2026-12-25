using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261225130000_FixPlanTrainingSessionSetNull")]
    public partial class FixPlanTrainingSessionSetNull : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TrainingSessions_PlanTrainings_PlanTrainingId",
                table: "TrainingSessions");

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingSessions_PlanTrainings_PlanTrainingId",
                table: "TrainingSessions",
                column: "PlanTrainingId",
                principalTable: "PlanTrainings",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TrainingSessions_PlanTrainings_PlanTrainingId",
                table: "TrainingSessions");

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingSessions_PlanTrainings_PlanTrainingId",
                table: "TrainingSessions",
                column: "PlanTrainingId",
                principalTable: "PlanTrainings",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }
    }
}
