using Apya.Platform.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    public partial class Add_FirmParameterHelp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Example",
                table: "AppFirmParameterDefinitions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Guidance",
                table: "AppFirmParameterDefinitions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Placeholder",
                table: "AppFirmParameterDefinitions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            // Önceden kurulmuş katalog: tohum var olan tanıma dokunmaz, yardım metinleri bir kez buradan gelir.
            FirmParameterHelpBackfill.Apply(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Example",
                table: "AppFirmParameterDefinitions");

            migrationBuilder.DropColumn(
                name: "Guidance",
                table: "AppFirmParameterDefinitions");

            migrationBuilder.DropColumn(
                name: "Placeholder",
                table: "AppFirmParameterDefinitions");
        }
    }
}
