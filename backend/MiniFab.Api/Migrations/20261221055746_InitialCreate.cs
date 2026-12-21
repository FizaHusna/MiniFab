using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MiniFab.Api.Migrations;

/// <inheritdoc />
public partial class _20261221055746_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EquipmentStateLogs",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                EquipmentId = table.Column<int>(type: "integer", nullable: false),
                State = table.Column<string>(type: "text", nullable: false),
                Start = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                End = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EquipmentStateLogs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Measurements",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                LotId = table.Column<int>(type: "integer", nullable: false),
                StepId = table.Column<int>(type: "integer", nullable: false),
                Value = table.Column<double>(type: "double precision", nullable: false),
                Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Measurements", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Steps",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Sequence = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Parameter = table.Column<string>(type: "text", nullable: true),
                Target = table.Column<double>(type: "double precision", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Steps", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Equipment",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "text", nullable: false),
                StepId = table.Column<int>(type: "integer", nullable: false),
                State = table.Column<string>(type: "text", nullable: false),
                StateSince = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Equipment", x => x.Id);
                table.ForeignKey(
                    name: "FK_Equipment_Steps_StepId",
                    column: x => x.StepId,
                    principalTable: "Steps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Lots",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                LotNumber = table.Column<string>(type: "text", nullable: false),
                Product = table.Column<string>(type: "text", nullable: false),
                WaferCount = table.Column<int>(type: "integer", nullable: false),
                CurrentStepId = table.Column<int>(type: "integer", nullable: false),
                EquipmentId = table.Column<int>(type: "integer", nullable: true),
                State = table.Column<string>(type: "text", nullable: false),
                HoldReason = table.Column<string>(type: "text", nullable: false),
                StateSince = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Lots", x => x.Id);
                table.ForeignKey(
                    name: "FK_Lots_Equipment_EquipmentId",
                    column: x => x.EquipmentId,
                    principalTable: "Equipment",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Lots_Steps_CurrentStepId",
                    column: x => x.CurrentStepId,
                    principalTable: "Steps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "LotHistory",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                LotId = table.Column<int>(type: "integer", nullable: false),
                Action = table.Column<string>(type: "text", nullable: false),
                StepName = table.Column<string>(type: "text", nullable: false),
                EquipmentName = table.Column<string>(type: "text", nullable: true),
                Comment = table.Column<string>(type: "text", nullable: true),
                Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LotHistory", x => x.Id);
                table.ForeignKey(
                    name: "FK_LotHistory_Lots_LotId",
                    column: x => x.LotId,
                    principalTable: "Lots",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Equipment_Name",
            table: "Equipment",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Equipment_StepId",
            table: "Equipment",
            column: "StepId");

        migrationBuilder.CreateIndex(
            name: "IX_LotHistory_LotId",
            table: "LotHistory",
            column: "LotId");

        migrationBuilder.CreateIndex(
            name: "IX_Lots_CurrentStepId",
            table: "Lots",
            column: "CurrentStepId");

        migrationBuilder.CreateIndex(
            name: "IX_Lots_EquipmentId",
            table: "Lots",
            column: "EquipmentId");

        migrationBuilder.CreateIndex(
            name: "IX_Lots_LotNumber",
            table: "Lots",
            column: "LotNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Steps_Sequence",
            table: "Steps",
            column: "Sequence",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EquipmentStateLogs");

        migrationBuilder.DropTable(
            name: "LotHistory");

        migrationBuilder.DropTable(
            name: "Measurements");

        migrationBuilder.DropTable(
            name: "Lots");

        migrationBuilder.DropTable(
            name: "Equipment");

        migrationBuilder.DropTable(
            name: "Steps");
    }
}
