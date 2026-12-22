using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FulboUY.Domain.Entities;
using FulboUY.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using static FulboUY.API.Tests.TestApi;

namespace FulboUY.API.Tests;

[TestClass]
public class ManualTeamsTests
{
    private const int MaxPlayers = 11;

    private static TestUser _organizer = null!;
    private static TestUser _admin = null!;
    private static TestUser _player = null!;
    private static TestUser _otherUser = null!;

    private Guid _matchId;

    /// <summary>Eleven players with the levels 1 to 10 and 5: 60 in total, six against five.</summary>
    [TestInitialize]
    public async Task PrepareBalancedMatchAsync()
    {
        SkipWithoutDatabase();

        _organizer ??= await SignUpAsync("Organizer");
        _admin ??= await SignUpAsync("Admin", UserRole.Admin);
        _player ??= await SignUpAsync("Player");
        _otherUser ??= await SignUpAsync("Other user");

        var match = new Match
        {
            Location = "Manual teams field", Date = DateTime.UtcNow.AddDays(7), FieldCost = 2000,
            MaxPlayers = MaxPlayers, Status = MatchStatus.Full, OrganizerId = _organizer.UserId
        };
        match.Participants.Add(new MatchParticipant { PlayerProfileId = _player.ProfileId, Level = 5 });
        for (var level = 1; level <= 10; level++)
            match.Participants.Add(new MatchParticipant { GuestName = $"Guest {level}", Level = level });
        _matchId = match.Id;
        await WithDatabaseAsync(async database =>
        {
            database.Matches.Add(match);
            await database.SaveChangesAsync();
        });
        (await BalanceAsync()).EnsureSuccessStatusCode();
    }

    [TestMethod]
    public async Task Swap_ExchangesTwoPlayers_AndRecalculatesTheBalance()
    {
        var before = await StoredParticipantsAsync();
        var (one, two) = PairWithDifferentLevels(before);
        var sizes = Sizes(before);

        var teams = await ReadAsync<JsonElement>(await SwapAsync(_organizer.Client, one.Id, two.Id));

        var after = await StoredParticipantsAsync();
        Sizes(after).Should().Equal(sizes);
        after.Single(p => p.Id == one.Id).TeamNumber.Should().Be(2);
        after.Single(p => p.Id == two.Id).TeamNumber.Should().Be(1);
        after.Where(p => p.Id != one.Id && p.Id != two.Id).Should()
            .OnlyContain(p => p.TeamNumber == before.Single(old => old.Id == p.Id).TeamNumber);

        var (sum1, sum2) = (Sum(after, 1), Sum(after, 2));
        teams.GetProperty("team1").GetProperty("totalSkill").GetInt32().Should().Be(sum1);
        teams.GetProperty("team2").GetProperty("totalSkill").GetInt32().Should().Be(sum2);
        teams.GetProperty("skillDifference").GetInt32().Should().Be(Math.Abs(sum1 - sum2));
    }

    [TestMethod]
    public async Task ModifiedByOrganizer_TellsWhetherTheProposalWasKept()
    {
        var (one, two) = PairWithDifferentLevels(await StoredParticipantsAsync());
        (await ModifiedAsync()).Should().BeFalse("the teams are the proposed ones");

        await SwapAsync(_organizer.Client, one.Id, two.Id);
        (await ModifiedAsync()).Should().BeTrue();

        await SwapAsync(_organizer.Client, two.Id, one.Id);
        (await ModifiedAsync()).Should().BeFalse("undoing the change leaves the proposed teams");

        await SwapAsync(_organizer.Client, one.Id, two.Id);
        (await BalanceAsync()).EnsureSuccessStatusCode();
        (await ModifiedAsync()).Should().BeFalse("balancing again makes a new proposal");
    }

    [TestMethod]
    [DataRow("admin", HttpStatusCode.OK)]
    [DataRow("player", HttpStatusCode.Forbidden)]
    [DataRow("other user", HttpStatusCode.NotFound)]
    [DataRow("anonymous", HttpStatusCode.Unauthorized)]
    public async Task Swap_IsOnlyForThoseWhoManage(string caller, HttpStatusCode expected)
    {
        var client = caller switch
        {
            "admin" => _admin.Client,
            "player" => _player.Client,
            "other user" => _otherUser.Client,
            _ => CreateAnonymousClient()
        };
        var (one, two) = PairWithDifferentLevels(await StoredParticipantsAsync());

        (await SwapAsync(client, one.Id, two.Id)).StatusCode.Should().Be(expected);

        (await StoredParticipantsAsync()).Single(p => p.Id == one.Id).TeamNumber
            .Should().Be(expected == HttpStatusCode.OK ? 2 : 1);
    }

    [TestMethod]
    public async Task Swap_RejectsPlayersOfTheSameTeamOrOfAnotherMatch()
    {
        var team1 = (await StoredParticipantsAsync()).Where(p => p.TeamNumber == 1).ToList();

        (await SwapAsync(_organizer.Client, team1[0].Id, team1[1].Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await SwapAsync(_organizer.Client, team1[0].Id, team1[0].Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await SwapAsync(_organizer.Client, team1[0].Id, Guid.NewGuid())).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ModifiedAsync()).Should().BeFalse();
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Swap_IsRejectedWithoutTeamsOrOnceTheMatchWasPlayed(bool played)
    {
        var participants = await StoredParticipantsAsync();
        var (one, two) = PairWithDifferentLevels(participants);
        if (played)
            await WithDatabaseAsync(async database =>
            {
                (await database.Matches.SingleAsync(match => match.Id == _matchId)).Status = MatchStatus.Played;
                await database.SaveChangesAsync();
            });
        else
            (await _organizer.Client.DeleteAsync($"/api/matches/{_matchId}/participants/{participants.Single(p => p.PlayerProfileId != null).Id}"))
                .EnsureSuccessStatusCode();

        (await SwapAsync(_organizer.Client, one.Id, two.Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ModifiedAsync()).Should().BeFalse();
    }

    private static (MatchParticipant One, MatchParticipant Two) PairWithDifferentLevels(List<MatchParticipant> participants) =>
        (from one in participants.Where(p => p.TeamNumber == 1 && p.PlayerProfileId == null)
         from two in participants.Where(p => p.TeamNumber == 2 && p.PlayerProfileId == null)
         where one.Level != two.Level
         select (one, two)).First();

    private static int[] Sizes(List<MatchParticipant> participants) =>
        [participants.Count(p => p.TeamNumber == 1), participants.Count(p => p.TeamNumber == 2)];

    private static int Sum(List<MatchParticipant> participants, int team) =>
        participants.Where(p => p.TeamNumber == team).Sum(p => p.Level!.Value);

    private Task<HttpResponseMessage> BalanceAsync() =>
        _organizer.Client.PostAsync($"/api/matches/{_matchId}/balance-teams", null);

    private Task<HttpResponseMessage> SwapAsync(HttpClient client, Guid first, Guid second) =>
        client.PostAsJsonAsync($"/api/matches/{_matchId}/teams/swap",
            new { firstParticipantId = first, secondParticipantId = second });

    private async Task<bool> ModifiedAsync() =>
        (await ReadAsync<JsonElement>(await _organizer.Client.GetAsync($"/api/matches/{_matchId}/teams")))
        .GetProperty("modifiedByOrganizer").GetBoolean();

    private async Task<List<MatchParticipant>> StoredParticipantsAsync()
    {
        List<MatchParticipant> stored = [];
        await WithDatabaseAsync(async database =>
            stored = await database.MatchParticipants.Where(p => p.MatchId == _matchId).ToListAsync());
        return stored;
    }
}
