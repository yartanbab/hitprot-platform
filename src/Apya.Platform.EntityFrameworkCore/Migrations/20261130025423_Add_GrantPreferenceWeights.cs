using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    public partial class Add_GrantPreferenceWeights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "DesiredProgramMultiplier",
                table: "AppGrantMatchWeights",
                type: "double precision",
                nullable: false,
                defaultValue: 1.0);

            migrationBuilder.AddColumn<double>(
                name: "PriorityTopicMultiplier",
                table: "AppGrantMatchWeights",
                type: "double precision",
                nullable: false,
                defaultValue: 1.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DesiredProgramMultiplier",
                table: "AppGrantMatchWeights");

            migrationBuilder.DropColumn(
                name: "PriorityTopicMultiplier",
                table: "AppGrantMatchWeights");
        }
    }
}
