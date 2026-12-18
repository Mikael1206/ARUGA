using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PupCms.Web.Data.Migrations;

/// <inheritdoc />
public partial class _20261206150138_AddFollowUpCancellationReason : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CancellationReason",
            table: "FollowUps",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "CancellationReason",
            table: "FollowUps");
    }
}
