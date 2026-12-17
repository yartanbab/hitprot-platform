using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    public partial class Hibe_AsamaIsleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Phase",
                table: "AppGrantStageTemplateSteps",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SystemPurpose",
                table: "AppGrantStageTemplateSteps",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Phase",
                table: "AppGrantStageTemplateSteps");

            migrationBuilder.DropColumn(
                name: "SystemPurpose",
                table: "AppGrantStageTemplateSteps");
        }
    }
}
