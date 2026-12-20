using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    public partial class Hibe_ProgramGecmisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppGrantHistoryImports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    FileName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ContentHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DatasetDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProgramCount = table.Column<int>(type: "integer", nullable: false),
                    PeriodCount = table.Column<int>(type: "integer", nullable: false),
                    AddedCount = table.Column<int>(type: "integer", nullable: false),
                    RemovedCount = table.Column<int>(type: "integer", nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppGrantHistoryImports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppGrantHistoryPrograms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Funder = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Evidence = table.Column<int>(type: "integer", nullable: false),
                    EligibleTypes = table.Column<int>(type: "integer", nullable: false),
                    IsSingleTypeRule = table.Column<bool>(type: "boolean", nullable: false),
                    IsPartial = table.Column<bool>(type: "boolean", nullable: false),
                    RequiresPartnership = table.Column<bool>(type: "boolean", nullable: true),
                    PartnershipNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    MinAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    MaxAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    AmountsObserved = table.Column<bool>(type: "boolean", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    CofinancingPercent = table.Column<int>(type: "integer", nullable: true),
                    DurationMonths = table.Column<int>(type: "integer", nullable: true),
                    SourceUrl = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppGrantHistoryPrograms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppGrantHistoryLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    GrantId = table.Column<Guid>(type: "uuid", nullable: false),
                    HistoryProgramId = table.Column<Guid>(type: "uuid", nullable: true),
                    DismissedFields = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppGrantHistoryLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppGrantHistoryLinks_AppGrantHistoryPrograms_HistoryProgram~",
                        column: x => x.HistoryProgramId,
                        principalTable: "AppGrantHistoryPrograms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppGrantHistoryLinks_AppGrants_GrantId",
                        column: x => x.GrantId,
                        principalTable: "AppGrants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppGrantHistoryPeriods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProgramId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    CountsInTotal = table.Column<bool>(type: "boolean", nullable: false),
                    AwardedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    SourceUrl = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppGrantHistoryPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppGrantHistoryPeriods_AppGrantHistoryPrograms_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "AppGrantHistoryPrograms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppGrantHistoryTypeCounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    PeriodId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppGrantHistoryTypeCounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppGrantHistoryTypeCounts_AppGrantHistoryPeriods_PeriodId",
                        column: x => x.PeriodId,
                        principalTable: "AppGrantHistoryPeriods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantHistoryLinks_GrantId",
                table: "AppGrantHistoryLinks",
                column: "GrantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantHistoryLinks_HistoryProgramId",
                table: "AppGrantHistoryLinks",
                column: "HistoryProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantHistoryPeriods_ProgramId",
                table: "AppGrantHistoryPeriods",
                column: "ProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantHistoryPrograms_SourceKey",
                table: "AppGrantHistoryPrograms",
                column: "SourceKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantHistoryTypeCounts_PeriodId_Type",
                table: "AppGrantHistoryTypeCounts",
                columns: new[] { "PeriodId", "Type" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppGrantHistoryImports");

            migrationBuilder.DropTable(
                name: "AppGrantHistoryLinks");

            migrationBuilder.DropTable(
                name: "AppGrantHistoryTypeCounts");

            migrationBuilder.DropTable(
                name: "AppGrantHistoryPeriods");

            migrationBuilder.DropTable(
                name: "AppGrantHistoryPrograms");
        }
    }
}
