using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261225140000_FixRemainingNoActionFKs")]
    public partial class FixRemainingNoActionFKs : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // TrainingSession.TrainingSetId → TrainingSet
            migrationBuilder.DropForeignKey(
                name: "FK_TrainingSessions_TrainingSets_TrainingSetId",
                table: "TrainingSessions");

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingSessions_TrainingSets_TrainingSetId",
                table: "TrainingSessions",
                column: "TrainingSetId",
                principalTable: "TrainingSets",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // AiPlans.CurrentWeekId → WeekPlans
            migrationBuilder.DropForeignKey(
                name: "FK_AiPlans_WeekPlans_CurrentWeekId",
                table: "AiPlans");

            migrationBuilder.AddForeignKey(
                name: "FK_AiPlans_WeekPlans_CurrentWeekId",
                table: "AiPlans",
                column: "CurrentWeekId",
                principalTable: "WeekPlans",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TrainingSessions_TrainingSets_TrainingSetId",
                table: "TrainingSessions");

            migrationBuilder.AddForeignKey(
                name: "FK_TrainingSessions_TrainingSets_TrainingSetId",
                table: "TrainingSessions",
                column: "TrainingSetId",
                principalTable: "TrainingSets",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.DropForeignKey(
                name: "FK_AiPlans_WeekPlans_CurrentWeekId",
                table: "AiPlans");

            migrationBuilder.AddForeignKey(
                name: "FK_AiPlans_WeekPlans_CurrentWeekId",
                table: "AiPlans",
                column: "CurrentWeekId",
                principalTable: "WeekPlans",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }
    }
}
