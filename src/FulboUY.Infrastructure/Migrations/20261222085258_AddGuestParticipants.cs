using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FulboUY.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddGuestParticipants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MatchParticipants_MatchId_PlayerProfileId",
                table: "MatchParticipants");

            migrationBuilder.RenameColumn(
                name: "IsUsed",
                table: "InviteLinks",
                newName: "IsRevoked");

            migrationBuilder.AlterColumn<Guid>(
                name: "PlayerProfileId",
                table: "MatchParticipants",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "GuestName",
                table: "MatchParticipants",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "MatchParticipants",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchParticipants_MatchId_PlayerProfileId",
                table: "MatchParticipants",
                columns: new[] { "MatchId", "PlayerProfileId" },
                unique: true,
                filter: "[PlayerProfileId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MatchParticipants_ProfileOrGuest",
                table: "MatchParticipants",
                sql: "([PlayerProfileId] IS NULL AND [GuestName] IS NOT NULL) OR ([PlayerProfileId] IS NOT NULL AND [GuestName] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MatchParticipants_MatchId_PlayerProfileId",
                table: "MatchParticipants");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MatchParticipants_ProfileOrGuest",
                table: "MatchParticipants");

            migrationBuilder.DropColumn(
                name: "GuestName",
                table: "MatchParticipants");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "MatchParticipants");

            migrationBuilder.RenameColumn(
                name: "IsRevoked",
                table: "InviteLinks",
                newName: "IsUsed");

            migrationBuilder.AlterColumn<Guid>(
                name: "PlayerProfileId",
                table: "MatchParticipants",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchParticipants_MatchId_PlayerProfileId",
                table: "MatchParticipants",
                columns: new[] { "MatchId", "PlayerProfileId" },
                unique: true);
        }
    }
}
