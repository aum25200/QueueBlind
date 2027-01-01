using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QueueBlind.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270101091743_TenantForeignKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_AspNetUsers_OrganizationId",
            table: "AspNetUsers",
            column: "OrganizationId");

        migrationBuilder.AddForeignKey(
            name: "FK_AspNetUsers_Organizations_OrganizationId",
            table: "AspNetUsers",
            column: "OrganizationId",
            principalTable: "Organizations",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_AuditLogs_Organizations_OrganizationId",
            table: "AuditLogs",
            column: "OrganizationId",
            principalTable: "Organizations",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AspNetUsers_Organizations_OrganizationId",
            table: "AspNetUsers");

        migrationBuilder.DropForeignKey(
            name: "FK_AuditLogs_Organizations_OrganizationId",
            table: "AuditLogs");

        migrationBuilder.DropIndex(
            name: "IX_AspNetUsers_OrganizationId",
            table: "AspNetUsers");
    }
}
