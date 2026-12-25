using System;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261224120000_AddUserExerciseRecord")]
    public partial class AddUserExerciseRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserExerciseRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserInfoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AchievedWeightKg = table.Column<float>(type: "real", nullable: true),
                    AchievedReps = table.Column<int>(type: "integer", nullable: true),
                    AchievedDurationSeconds = table.Column<int>(type: "integer", nullable: true),
                    RealOneRepMaxKg = table.Column<float>(type: "real", nullable: true),
                    EstimatedOneRepMaxKg = table.Column<float>(type: "real", nullable: true),
                    TrainingSessionId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserExerciseRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserExerciseRecords_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserExerciseRecords_TrainingSessions_TrainingSessionId",
                        column: x => x.TrainingSessionId,
                        principalTable: "TrainingSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_UserExerciseRecords_UserInfos_UserInfoId",
                        column: x => x.UserInfoId,
                        principalTable: "UserInfos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserExerciseRecords_ExerciseId",
                table: "UserExerciseRecords",
                column: "ExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_UserExerciseRecords_TrainingSessionId",
                table: "UserExerciseRecords",
                column: "TrainingSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_UserExerciseRecords_UserInfoId",
                table: "UserExerciseRecords",
                column: "UserInfoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "UserExerciseRecords");
        }
    }
}
