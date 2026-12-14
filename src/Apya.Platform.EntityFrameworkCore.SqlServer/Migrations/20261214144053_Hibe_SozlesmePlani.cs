using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    public partial class Hibe_SozlesmePlani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "GrantApplicationId",
                table: "AppGrantApplicationMessages",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "GrantInterestId",
                table: "AppGrantApplicationMessages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppGrantContracts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GrantApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ContractNo = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SignedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    TotalBudget = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    GrantAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    SupportRatePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    CurrentStep = table.Column<int>(type: "int", nullable: false),
                    PlanJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DifferenceReason = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApprovedByName = table.Column<string>(type: "nvarchar(96)", maxLength: 96, nullable: true),
                    ApprovedByRole = table.Column<int>(type: "int", nullable: true),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppGrantContracts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppGrantContracts_AppGrantApplications_GrantApplicationId",
                        column: x => x.GrantApplicationId,
                        principalTable: "AppGrantApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppGrantContractFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GrantContractId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    StoredFileName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    UploaderName = table.Column<string>(type: "nvarchar(96)", maxLength: 96, nullable: false),
                    ReadStatus = table.Column<int>(type: "int", nullable: false),
                    ReadRequestedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReadRequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PageCount = table.Column<int>(type: "int", nullable: true),
                    IsTruncated = table.Column<bool>(type: "bit", nullable: false),
                    ReadError = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    ProposalJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppGrantContractFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppGrantContractFiles_AppGrantContracts_GrantContractId",
                        column: x => x.GrantContractId,
                        principalTable: "AppGrantContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantApplicationMessages_GrantInterestId",
                table: "AppGrantApplicationMessages",
                column: "GrantInterestId");

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantContractFiles_GrantContractId",
                table: "AppGrantContractFiles",
                column: "GrantContractId");

            migrationBuilder.CreateIndex(
                name: "IX_AppGrantContracts_GrantApplicationId",
                table: "AppGrantContracts",
                column: "GrantApplicationId",
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppGrantContractFiles");

            migrationBuilder.DropTable(
                name: "AppGrantContracts");

            migrationBuilder.DropIndex(
                name: "IX_AppGrantApplicationMessages_GrantInterestId",
                table: "AppGrantApplicationMessages");

            migrationBuilder.DropColumn(
                name: "GrantInterestId",
                table: "AppGrantApplicationMessages");

            migrationBuilder.AlterColumn<Guid>(
                name: "GrantApplicationId",
                table: "AppGrantApplicationMessages",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
