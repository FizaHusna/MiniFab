using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MiniFab.Api.Migrations;

/// <inheritdoc />
public partial class _20261222072749_AddSpc : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "OutOfControl",
            table: "Measurements",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "ControlLimits",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                StepId = table.Column<int>(type: "integer", nullable: false),
                Mean = table.Column<double>(type: "double precision", nullable: false),
                Sigma = table.Column<double>(type: "double precision", nullable: false),
                Ucl = table.Column<double>(type: "double precision", nullable: false),
                Lcl = table.Column<double>(type: "double precision", nullable: false),
                SampleSize = table.Column<int>(type: "integer", nullable: false),
                CalculatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ControlLimits", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SpcAlarms",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                LotId = table.Column<int>(type: "integer", nullable: false),
                StepId = table.Column<int>(type: "integer", nullable: false),
                MeasurementId = table.Column<int>(type: "integer", nullable: false),
                Message = table.Column<string>(type: "text", nullable: false),
                Acknowledged = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SpcAlarms", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ControlLimits_StepId",
            table: "ControlLimits",
            column: "StepId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ControlLimits");

        migrationBuilder.DropTable(
            name: "SpcAlarms");

        migrationBuilder.DropColumn(
            name: "OutOfControl",
            table: "Measurements");
    }
}
