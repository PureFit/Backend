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
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""UserExerciseRecords"" (
    ""Id"" uuid NOT NULL,
    ""UserInfoId"" uuid NOT NULL,
    ""ExerciseId"" uuid NOT NULL,
    ""Date"" timestamp with time zone NOT NULL,
    ""AchievedWeightKg"" real,
    ""AchievedReps"" integer,
    ""AchievedDurationSeconds"" integer,
    ""RealOneRepMaxKg"" real,
    ""EstimatedOneRepMaxKg"" real,
    ""TrainingSessionId"" uuid,
    CONSTRAINT ""PK_UserExerciseRecords"" PRIMARY KEY (""Id"")
);");

            migrationBuilder.Sql(@"
DO $$ BEGIN
    ALTER TABLE ""UserExerciseRecords"" ADD CONSTRAINT ""FK_UserExerciseRecords_Exercises_ExerciseId""
        FOREIGN KEY (""ExerciseId"") REFERENCES ""Exercises""(""Id"") ON DELETE CASCADE;
EXCEPTION WHEN duplicate_object THEN NULL;
END $$;");

            migrationBuilder.Sql(@"
DO $$ BEGIN
    ALTER TABLE ""UserExerciseRecords"" ADD CONSTRAINT ""FK_UserExerciseRecords_TrainingSessions_TrainingSessionId""
        FOREIGN KEY (""TrainingSessionId"") REFERENCES ""TrainingSessions""(""Id"") ON DELETE SET NULL;
EXCEPTION WHEN duplicate_object THEN NULL;
END $$;");

            migrationBuilder.Sql(@"
DO $$ BEGIN
    ALTER TABLE ""UserExerciseRecords"" ADD CONSTRAINT ""FK_UserExerciseRecords_UserInfos_UserInfoId""
        FOREIGN KEY (""UserInfoId"") REFERENCES ""UserInfos""(""Id"") ON DELETE CASCADE;
EXCEPTION WHEN duplicate_object THEN NULL;
END $$;");

            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""IX_UserExerciseRecords_ExerciseId"" ON ""UserExerciseRecords"" (""ExerciseId"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""IX_UserExerciseRecords_TrainingSessionId"" ON ""UserExerciseRecords"" (""TrainingSessionId"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""IX_UserExerciseRecords_UserInfoId"" ON ""UserExerciseRecords"" (""UserInfoId"");");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "UserExerciseRecords");
        }
    }
}
