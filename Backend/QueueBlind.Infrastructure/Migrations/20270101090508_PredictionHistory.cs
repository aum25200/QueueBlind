using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QueueBlind.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270101090508_PredictionHistory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<double>(
            name: "QueueLength",
            table: "WaitPredictions",
            type: "double precision",
            nullable: false,
            defaultValue: 0.0);

        migrationBuilder.AddColumn<double>(
            name: "DepartureRatePerMinute",
            table: "ServiceAreas",
            type: "double precision",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "QueueLength",
            table: "WaitPredictions");

        migrationBuilder.DropColumn(
            name: "DepartureRatePerMinute",
            table: "ServiceAreas");
    }
}
