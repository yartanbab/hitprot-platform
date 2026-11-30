using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    public partial class Add_GrantLearningData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppFirmProfileSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SchemaVersion = table.Column<int>(type: "int", nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppFirmProfileSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppGrantLearningEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    GrantCallId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProfileSnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MatchScore = table.Column<int>(type: "int", nullable: false),
                    Bucket = table.Column<int>(type: "int", nullable: false),
                    IsDesiredProgram = table.Column<bool>(type: "bit", nullable: false),
                    PreferenceExclusion = table.Column<int>(type: "int", nullable: false),
                    DismissReason = table.Column<int>(type: "int", nullable: true),
                    DecisionOutcome = table.Column<int>(type: "int", nullable: true),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppGrantLearningEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppGrantLearningEvents_AppFirmProfileSnapshots_ProfileSnapshotId",
                        column: x => x.ProfileSnapshotId,
                        principalTable: "AppFirmProfileSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppGrantLearningEvents_AppGrantCalls_GrantCallId",
                        column: x => x.GrantCallId,
                        principalTable: "AppGrantCalls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppFirmProfileSnapshots_TenantId_ContentHash",
                table: "AppFirmProfileSnapshots",
                columns: new[] { "TenantId", "ContentHash" });

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantLearningEvents_GrantCallId",
                table: "AppGrantLearningEvents",
                column: "GrantCallId");

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantLearningEvents_ProfileSnapshotId",
                table: "AppGrantLearningEvents",
                column: "ProfileSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantLearningEvents_TenantId_GrantCallId_Kind_CreationTime",
                table: "AppGrantLearningEvents",
                columns: new[] { "TenantId", "GrantCallId", "Kind", "CreationTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppGrantLearningEvents");

            migrationBuilder.DropTable(
                name: "AppFirmProfileSnapshots");
        }
    }
}
