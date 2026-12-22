using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FulboUY.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProposedTeams : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ProposedTeamNumber",
                table: "MatchParticipants",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Teams could not be changed by hand before, so the existing ones are the proposed ones
            migrationBuilder.Sql("EXEC(N'UPDATE MatchParticipants SET ProposedTeamNumber = TeamNumber')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProposedTeamNumber",
                table: "MatchParticipants");
        }
    }
}
