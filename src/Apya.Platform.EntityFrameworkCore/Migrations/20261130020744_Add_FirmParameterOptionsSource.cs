using Apya.Platform.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    public partial class Add_FirmParameterOptionsSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OptionsSource",
                table: "AppFirmParameterDefinitions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Çoklu seçime (49-51) çevrilen serbest metinler bir kez pasife alınır; yenileri tohumdan gelir.
            FirmParameterListRetirement.Apply(migrationBuilder, 20, 29, 30);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            FirmParameterListRetirement.Revert(migrationBuilder, 20, 29, 30);

            migrationBuilder.DropColumn(
                name: "OptionsSource",
                table: "AppFirmParameterDefinitions");
        }
    }
}
