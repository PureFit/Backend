using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261226130000_AddExerciseTypeAiFields")]
    public partial class AddExerciseTypeAiFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AiDifficulty",
                table: "ExerciseTypes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiMuscleSharesJson",
                table: "ExerciseTypes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AiPromptVersion",
                table: "ExerciseTypes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiModel",
                table: "ExerciseTypes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AiEvaluatedAt",
                table: "ExerciseTypes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AiVerifiedByHuman",
                table: "ExerciseTypes",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AiDifficulty",          table: "ExerciseTypes");
            migrationBuilder.DropColumn(name: "AiMuscleSharesJson",     table: "ExerciseTypes");
            migrationBuilder.DropColumn(name: "AiPromptVersion",        table: "ExerciseTypes");
            migrationBuilder.DropColumn(name: "AiModel",                table: "ExerciseTypes");
            migrationBuilder.DropColumn(name: "AiEvaluatedAt",          table: "ExerciseTypes");
            migrationBuilder.DropColumn(name: "AiVerifiedByHuman",      table: "ExerciseTypes");
        }
    }
}
