using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FulboUY.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using static FulboUY.API.Tests.TestApi;

namespace FulboUY.API.Tests;

[TestClass]
public class InvitationTests
{
    private const int MaxPlayers = 10;

    private static TestUser _organizer = null!;
    private static TestUser _player = null!;
    private static TestUser _otherUser = null!;

    private readonly HttpClient _guest = SkipOrCreateGuest();
    private Guid _matchId;
    private string _token = null!;

    private string LinkPath => $"/api/matches/{_matchId}/invite-link";
    private string InvitationPath => $"/api/invitations/{_token}";

    [TestInitialize]
    public async Task PrepareLinkAsync()
    {
        _organizer ??= await SignUpAsync("Organizer");
        _player ??= await SignUpAsync("Player");
        _otherUser ??= await SignUpAsync("Other user");

        var match = await ReadAsync<JsonElement>(await _organizer.Client.PostAsJsonAsync("/api/matches",
            new { location = "Invitation field", date = DateTime.UtcNow.AddDays(7), fieldCost = 2000, maxPlayers = MaxPlayers }));
        _matchId = match.GetProperty("id").GetGuid();
        _token = await CreateLinkAsync();
    }

    [TestMethod]
    public async Task Guest_JoinsWithOnlyAName_AndGainsNoOtherAccess()
    {
        var invitation = await ReadAsync<JsonElement>(await _guest.GetAsync(InvitationPath));
        var joined = await JoinAsync("Ana");

        invitation.GetProperty("location").GetString().Should().Be("Invitation field");
        invitation.EnumerateObject().Select(property => property.Name)
            .Should().BeEquivalentTo("location", "date", "maxPlayers", "participantCount");
        joined.StatusCode.Should().Be(HttpStatusCode.Created);
        var participant = (await ParticipantsAsync()).Single();
        participant.GetProperty("playerName").GetString().Should().Be("Ana");
        participant.GetProperty("userId").ValueKind.Should().Be(JsonValueKind.Null);
        (await _guest.GetAsync($"/api/matches/{_matchId}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [TestMethod]
    public async Task Dates_AreReturnedAsUtc()
    {
        var match = await _organizer.Client.GetAsync($"/api/matches/{_matchId}");
        var invitation = await _guest.GetAsync(InvitationPath);

        foreach (var response in new[] { match, invitation })
            (await ReadAsync<JsonElement>(response)).GetProperty("date").GetString().Should().EndWith("Z");
    }

    [TestMethod]
    public async Task Join_RejectsABlankLongOrRepeatedName()
    {
        await JoinAsync("Ana");

        (await JoinAsync(" ")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await JoinAsync(new string('a', 101))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await JoinAsync("ANA")).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ParticipantsAsync()).Should().HaveCount(1);
    }

    [TestMethod]
    public async Task Join_WhenManyGuestsArriveTogether_NeverExceedsTheSpots()
    {
        var responses = await Task.WhenAll(Enumerable.Range(1, MaxPlayers * 2).Select(i => JoinAsync($"Guest {i}")));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).Should().Be(MaxPlayers);
        responses.Count(response => response.StatusCode == HttpStatusCode.Conflict).Should().Be(MaxPlayers);
        (await ParticipantsAsync()).Should().HaveCount(MaxPlayers);
        (await _guest.GetAsync(InvitationPath)).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [TestMethod]
    public async Task Join_WithTheSameNameAtOnce_IsAcceptedOnce()
    {
        var responses = await Task.WhenAll(Enumerable.Range(1, 5).Select(_ => JoinAsync("Ana")));

        responses.Count(response => response.StatusCode == HttpStatusCode.Created).Should().Be(1);
        (await ParticipantsAsync()).Should().HaveCount(1);
    }

    [TestMethod]
    public async Task Player_JoinsWithTheirAccount_AndCanThenSeeTheMatch()
    {
        var anonymous = await _guest.PostAsync($"{InvitationPath}/players", null);
        var joined = await _player.Client.PostAsync($"{InvitationPath}/players", null);
        var again = await _player.Client.PostAsync($"{InvitationPath}/players", null);

        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        joined.StatusCode.Should().Be(HttpStatusCode.Created);
        (await ReadAsync<JsonElement>(joined)).GetProperty("matchId").GetGuid().Should().Be(_matchId);
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await _player.Client.GetAsync($"/api/matches/{_matchId}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [TestMethod]
    public async Task Deactivate_ClosesTheLink_AndANewOneReplacesIt()
    {
        var sameToken = await CreateLinkAsync();
        var deactivated = await _organizer.Client.DeleteAsync(LinkPath);
        var oldLink = await _guest.GetAsync(InvitationPath);
        var joinWithOldLink = await JoinAsync("Ana");
        var noActiveLink = await _organizer.Client.GetAsync(LinkPath);
        var newToken = await CreateLinkAsync();

        sameToken.Should().Be(_token);
        deactivated.StatusCode.Should().Be(HttpStatusCode.NoContent);
        oldLink.StatusCode.Should().Be(HttpStatusCode.NotFound);
        joinWithOldLink.StatusCode.Should().Be(HttpStatusCode.NotFound);
        noActiveLink.StatusCode.Should().Be(HttpStatusCode.NoContent);
        newToken.Should().NotBe(_token);
    }

    [TestMethod]
    public async Task Link_StopsWorkingAfterItsDate()
    {
        await WithDatabaseAsync(async database =>
        {
            (await database.InviteLinks.SingleAsync(link => link.MatchId == _matchId)).ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await database.SaveChangesAsync();
        });

        (await _guest.GetAsync(InvitationPath)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await JoinAsync("Ana")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task ManagingTheLinkAndLevels_IsOnlyForThoseWhoManage()
    {
        await _player.Client.PostAsync($"{InvitationPath}/players", null);
        var participantId = (await ParticipantsAsync()).Single().GetProperty("id").GetGuid();

        foreach (var (client, expected) in new[]
        {
            (_player.Client, HttpStatusCode.Forbidden),
            (_otherUser.Client, HttpStatusCode.NotFound),
            (_guest, HttpStatusCode.Unauthorized)
        })
        {
            (await client.PostAsync(LinkPath, null)).StatusCode.Should().Be(expected);
            (await client.GetAsync(LinkPath)).StatusCode.Should().Be(expected);
            (await client.DeleteAsync(LinkPath)).StatusCode.Should().Be(expected);
            (await SetLevelAsync(client, participantId, 7)).StatusCode.Should().Be(expected);
        }
        (await _guest.GetAsync(InvitationPath)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [TestMethod]
    public async Task Teams_NeedTheLevelOfEveryGuest()
    {
        for (var i = 1; i <= MaxPlayers; i++) await JoinAsync($"Guest {i}");
        var balancePath = $"/api/matches/{_matchId}/balance-teams";

        var withoutLevels = await _organizer.Client.PostAsync(balancePath, null);
        foreach (var participant in await ParticipantsAsync())
            (await SetLevelAsync(_organizer.Client, participant.GetProperty("id").GetGuid(), 6))
                .StatusCode.Should().Be(HttpStatusCode.OK);
        var withLevels = await _organizer.Client.PostAsync(balancePath, null);

        withoutLevels.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var teams = await ReadAsync<JsonElement>(withLevels);
        teams.GetProperty("team1").GetProperty("players").GetArrayLength().Should().Be(MaxPlayers / 2);
        teams.GetProperty("team2").GetProperty("players").GetArrayLength().Should().Be(MaxPlayers / 2);
        (await ParticipantsAsync()).Should().OnlyContain(participant => participant.GetProperty("level").GetInt32() == 6);
    }

    [TestMethod]
    public async Task Organizer_ConfirmsThePaymentOfAGuest()
    {
        await JoinAsync("Ana");
        await JoinAsync("Beto");
        var ana = (await ParticipantsAsync()).Single(p => p.GetProperty("playerName").GetString() == "Ana");
        var matchPath = $"/api/matches/{_matchId}";

        var response = await _organizer.Client.PostAsync(
            $"{matchPath}/participants/{ana.GetProperty("id").GetGuid()}/pay", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payments = await ReadAsync<JsonElement>(await _organizer.Client.GetAsync($"{matchPath}/payment-status"));
        payments.EnumerateArray().Where(p => p.GetProperty("hasPaid").GetBoolean())
            .Select(p => p.GetProperty("playerName").GetString()).Should().Equal("Ana");
        var cost = await ReadAsync<JsonElement>(await _organizer.Client.GetAsync($"{matchPath}/cost-split"));
        cost.GetProperty("paidCount").GetInt32().Should().Be(1);
        cost.GetProperty("pendingCount").GetInt32().Should().Be(1);
    }

    [TestMethod]
    public async Task SetLevel_RejectsValuesOutOfRange()
    {
        await JoinAsync("Ana");
        var participantId = (await ParticipantsAsync()).Single().GetProperty("id").GetGuid();

        (await SetLevelAsync(_organizer.Client, participantId, 0)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await SetLevelAsync(_organizer.Client, participantId, 11)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await SetLevelAsync(_organizer.Client, Guid.NewGuid(), 5)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static HttpClient SkipOrCreateGuest()
    {
        SkipWithoutDatabase();
        return CreateAnonymousClient();
    }

    private async Task<string> CreateLinkAsync()
    {
        var link = await ReadAsync<JsonElement>(await _organizer.Client.PostAsync(LinkPath, null));
        return link.GetProperty("token").GetString()!;
    }

    private Task<HttpResponseMessage> JoinAsync(string name) =>
        _guest.PostAsJsonAsync($"{InvitationPath}/guests", new { name, privacyVersion = TestApi.PrivacyVersion });

    private Task<HttpResponseMessage> SetLevelAsync(HttpClient client, Guid participantId, int level) =>
        client.PutAsJsonAsync($"/api/matches/{_matchId}/participants/{participantId}/level", new { level });

    private async Task<List<JsonElement>> ParticipantsAsync() =>
        (await ReadAsync<JsonElement>(await _organizer.Client.GetAsync($"/api/matches/{_matchId}/participants")))
            .EnumerateArray().ToList();
}
