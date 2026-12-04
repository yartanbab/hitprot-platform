using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <summary>
    /// Faz 3 · Proje durumu. Ölü IsApproved (hiçbir yerden atanmıyordu) kalkar; mevcut projeler
    /// Devam ediyor (Active = 1) olur. StatusReason kapatma/yeniden açma gerekçesini tutar.
    /// </summary>
    public partial class Add_ProjectStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "AppProjects");

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "AppProjects",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "StatusReason",
                table: "AppProjects",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "AppProjects");

            migrationBuilder.DropColumn(
                name: "StatusReason",
                table: "AppProjects");

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "AppProjects",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
