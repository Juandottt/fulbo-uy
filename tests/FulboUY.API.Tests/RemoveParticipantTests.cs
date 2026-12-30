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
public class RemoveParticipantTests
{
    private const int MaxPlayers = 10;

    private static TestUser _organizer = null!;
    private static TestUser _admin = null!;
    private static TestUser _player = null!;
    private static TestUser _otherUser = null!;

    private Guid _matchId;
    private Guid _playerParticipantId;
    private string _token = null!;

    [TestInitialize]
    public async Task PrepareFullMatchWithTeamsAsync()
    {
        SkipWithoutDatabase();

        _organizer ??= await SignUpAsync("Organizer");
        _admin ??= await SignUpAsync("Admin", UserRole.Admin);
        _player ??= await SignUpAsync("Player");
        _otherUser ??= await SignUpAsync("Other user");

        var match = await ReadAsync<JsonElement>(await _organizer.Client.PostAsJsonAsync("/api/matches",
            new { location = "Removal field", date = DateTime.UtcNow.AddDays(7), fieldCost = 2000, maxPlayers = MaxPlayers }));
        _matchId = match.GetProperty("id").GetGuid();
        var link = await ReadAsync<JsonElement>(await _organizer.Client.PostAsync($"/api/matches/{_matchId}/invite-link", null));
        _token = link.GetProperty("token").GetString()!;

        var joined = await ReadAsync<JsonElement>(await _player.Client.PostAsync($"/api/invitations/{_token}/players", null));
        _playerParticipantId = joined.GetProperty("id").GetGuid();
        for (var i = 1; i < MaxPlayers; i++) (await JoinAsync($"Guest {i}")).EnsureSuccessStatusCode();

        await ChangeMatchAsync(stored =>
        {
            foreach (var participant in stored.Participants) participant.Level = 5;
        });
        (await BalanceAsync()).EnsureSuccessStatusCode();
    }

    [TestMethod]
    public async Task Remove_FreesTheSpot_AndClearsTheTeams()
    {
        var response = await RemoveAsync(_organizer.Client);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var match = await StoredMatchAsync();
        match.Status.Should().Be(MatchStatus.Open);
        match.Participants.Should().HaveCount(MaxPlayers - 1).And.OnlyContain(participant => participant.TeamNumber == 0);
        match.Participants.Should().NotContain(participant => participant.Id == _playerParticipantId);
        (await _player.Client.GetAsync($"/api/matches/{_matchId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // The same link takes the replacement, and the match is full again.
        (await JoinAsync("Replacement")).StatusCode.Should().Be(HttpStatusCode.Created);
        (await StoredMatchAsync()).Status.Should().Be(MatchStatus.Full);
        (await JoinAsync("One too many")).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [TestMethod]
    [DataRow("admin", HttpStatusCode.NoContent)]
    [DataRow("player", HttpStatusCode.Forbidden)]
    [DataRow("other user", HttpStatusCode.NotFound)]
    [DataRow("anonymous", HttpStatusCode.Unauthorized)]
    public async Task Remove_IsOnlyForThoseWhoManage(string caller, HttpStatusCode expected)
    {
        var client = caller switch
        {
            "admin" => _admin.Client,
            "player" => _player.Client,
            "other user" => _otherUser.Client,
            _ => CreateAnonymousClient()
        };

        (await RemoveAsync(client)).StatusCode.Should().Be(expected);
        (await StoredMatchAsync()).Participants.Should()
            .HaveCount(expected == HttpStatusCode.NoContent ? MaxPlayers - 1 : MaxPlayers);
    }

    [TestMethod]
    public async Task Remove_IsRejectedWhileThePaymentIsConfirmed()
    {
        var payment = $"/api/matches/{_matchId}/participants/{_playerParticipantId}/pay";
        (await _organizer.Client.PostAsync(payment, null)).EnsureSuccessStatusCode();

        (await RemoveAsync(_organizer.Client)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await StoredMatchAsync()).Participants.Should().HaveCount(MaxPlayers);

        (await _organizer.Client.DeleteAsync(payment)).EnsureSuccessStatusCode();
        (await RemoveAsync(_organizer.Client)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Remove_IsRejectedOnceTheMatchStartedOrWasPlayed(bool played)
    {
        await ChangeMatchAsync(match =>
        {
            if (played) match.Status = MatchStatus.Played;
            else match.Date = DateTime.UtcNow.AddMinutes(-1);
        });

        (await RemoveAsync(_organizer.Client)).StatusCode.Should().Be(HttpStatusCode.Conflict);

        var stored = await StoredMatchAsync();
        stored.Participants.Should().HaveCount(MaxPlayers).And.OnlyContain(participant => participant.TeamNumber != 0);
    }

    [TestMethod]
    public async Task Remove_FailsForSomeoneWhoIsNotInThatMatch()
    {
        (await RemoveAsync(_organizer.Client, Guid.NewGuid())).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await RemoveAsync(_organizer.Client)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await RemoveAsync(_organizer.Client)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await StoredMatchAsync()).Participants.Should().HaveCount(MaxPlayers - 1);
    }

    [TestMethod]
    public async Task Remove_WhileTheTeamsAreBalanced_NeverLeavesOutdatedTeams()
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var participantId = (await StoredMatchAsync()).Participants.First().Id;

            var responses = await Task.WhenAll(BalanceAsync(), RemoveAsync(_organizer.Client, participantId));

            responses[0].StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.BadRequest);
            responses[1].StatusCode.Should().Be(HttpStatusCode.NoContent);
            (await StoredMatchAsync()).Participants.Should().OnlyContain(participant => participant.TeamNumber == 0);

            (await JoinAsync($"Replacement {attempt}")).EnsureSuccessStatusCode();
            await ChangeMatchAsync(match =>
            {
                foreach (var participant in match.Participants) participant.Level = 5;
            });
        }
    }

    private Task<HttpResponseMessage> RemoveAsync(HttpClient client, Guid? participantId = null) =>
        client.DeleteAsync($"/api/matches/{_matchId}/participants/{participantId ?? _playerParticipantId}");

    private Task<HttpResponseMessage> BalanceAsync() =>
        _organizer.Client.PostAsync($"/api/matches/{_matchId}/balance-teams", null);

    private Task<HttpResponseMessage> JoinAsync(string name) =>
        CreateAnonymousClient().PostAsJsonAsync($"/api/invitations/{_token}/guests", new { name, privacyVersion = TestApi.PrivacyVersion });

    private Task ChangeMatchAsync(Action<Match> change) => WithDatabaseAsync(async database =>
    {
        change(await database.Matches.Include(match => match.Participants).SingleAsync(match => match.Id == _matchId));
        await database.SaveChangesAsync();
    });

    private async Task<Match> StoredMatchAsync()
    {
        Match? stored = null;
        await WithDatabaseAsync(async database =>
            stored = await database.Matches.Include(match => match.Participants).SingleAsync(match => match.Id == _matchId));
        return stored!;
    }
}
