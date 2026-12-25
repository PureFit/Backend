using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261225120000_FixCurrentPlanIdSetNull")]
    public partial class FixCurrentPlanIdSetNull : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop the existing NO ACTION constraint
            migrationBuilder.DropForeignKey(
                name: "FK_UserInfos_AiPlans_CurrentPlanId",
                table: "UserInfos");

            // Re-add with SET NULL so Postgres auto-nulls CurrentPlanId when AIPlan is deleted
            migrationBuilder.AddForeignKey(
                name: "FK_UserInfos_AiPlans_CurrentPlanId",
                table: "UserInfos",
                column: "CurrentPlanId",
                principalTable: "AiPlans",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserInfos_AiPlans_CurrentPlanId",
                table: "UserInfos");

            migrationBuilder.AddForeignKey(
                name: "FK_UserInfos_AiPlans_CurrentPlanId",
                table: "UserInfos",
                column: "CurrentPlanId",
                principalTable: "AiPlans",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }
    }
}
