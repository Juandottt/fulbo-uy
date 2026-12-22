using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FulboUY.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchOrganizer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OrganizerId",
                table: "Matches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Matches_OrganizerId",
                table: "Matches",
                column: "OrganizerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Matches_Users_OrganizerId",
                table: "Matches",
                column: "OrganizerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Matches_Users_OrganizerId",
                table: "Matches");

            migrationBuilder.DropIndex(
                name: "IX_Matches_OrganizerId",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "OrganizerId",
                table: "Matches");
        }
    }
}
