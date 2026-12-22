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
public class MatchPermissionTests
{
    public enum Caller { Organizer, Admin, Participant, OtherUser, Anonymous }

    private static TestUser _organizer = null!;
    private static TestUser _admin = null!;
    private static TestUser _participant = null!;
    private static TestUser _otherUser = null!;

    private Guid _matchId;
    private Guid _participantId;

    [TestInitialize]
    public async Task PrepareMatchAsync()
    {
        SkipWithoutDatabase();

        _organizer ??= await SignUpAsync("Organizer");
        _admin ??= await SignUpAsync("Admin", UserRole.Admin);
        _participant ??= await SignUpAsync("Participant");
        _otherUser ??= await SignUpAsync("Other user");

        _matchId = (await CreateMatchAsync(_organizer)).GetProperty("id").GetGuid();
        _participantId = await AddParticipantAsync(_matchId, _participant);
        await WithDatabaseAsync(async database =>
        {
            (await database.Matches.SingleAsync(match => match.Id == _matchId)).Status = MatchStatus.Full;
            (await database.MatchParticipants.SingleAsync(participant => participant.Id == _participantId)).Level = 5;
            await database.SaveChangesAsync();
        });
    }

    [TestMethod]
    [DynamicData(nameof(ReadCases), DynamicDataSourceType.Method)]
    public async Task ReadEndpoints_AnswerOnlyToThoseWhoCanView(string path, Caller caller, HttpStatusCode expected)
    {
        var response = await ClientOf(caller).GetAsync($"/api/matches/{_matchId}{path}");

        response.StatusCode.Should().Be(expected);
    }

    private static IEnumerable<object[]> ReadCases() =>
        from path in new[] { "", "/participants", "/teams", "/cost-split", "/payment-status" }
        from access in new[]
        {
            (Caller.Organizer, HttpStatusCode.OK),
            (Caller.Admin, HttpStatusCode.OK),
            (Caller.Participant, HttpStatusCode.OK),
            (Caller.OtherUser, HttpStatusCode.NotFound),
            (Caller.Anonymous, HttpStatusCode.Unauthorized)
        }
        select new object[] { path, access.Item1, access.Item2 };

    [TestMethod]
    [DataRow(Caller.Organizer, true)]
    [DataRow(Caller.Admin, true)]
    [DataRow(Caller.Participant, true)]
    [DataRow(Caller.OtherUser, false)]
    public async Task List_ContainsOnlyVisibleMatches(Caller caller, bool visible)
    {
        (await ListedMatchIdsAsync(caller)).Contains(_matchId).Should().Be(visible);
    }

    [TestMethod]
    public async Task List_WithoutLogin_IsUnauthorized()
    {
        var response = await ClientOf(Caller.Anonymous).GetAsync("/api/matches");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [TestMethod]
    [DataRow(Caller.Organizer, HttpStatusCode.OK)]
    [DataRow(Caller.Admin, HttpStatusCode.OK)]
    [DataRow(Caller.Participant, HttpStatusCode.Forbidden)]
    [DataRow(Caller.OtherUser, HttpStatusCode.NotFound)]
    [DataRow(Caller.Anonymous, HttpStatusCode.Unauthorized)]
    public async Task BalanceTeams_IsOnlyForThoseWhoManage(Caller caller, HttpStatusCode expected)
    {
        var response = await ClientOf(caller).PostAsync($"/api/matches/{_matchId}/balance-teams", null);

        response.StatusCode.Should().Be(expected);
        ((await StoredParticipantAsync()).TeamNumber != 0).Should().Be(expected == HttpStatusCode.OK);
    }

    [TestMethod]
    [DataRow(Caller.Organizer, HttpStatusCode.OK)]
    [DataRow(Caller.Admin, HttpStatusCode.OK)]
    [DataRow(Caller.Participant, HttpStatusCode.Forbidden)]
    [DataRow(Caller.OtherUser, HttpStatusCode.NotFound)]
    [DataRow(Caller.Anonymous, HttpStatusCode.Unauthorized)]
    public async Task ConfirmPayment_IsOnlyForThoseWhoManage(Caller caller, HttpStatusCode expected)
    {
        var response = await ClientOf(caller)
            .PostAsync($"/api/matches/{_matchId}/participants/{_participantId}/pay", null);

        response.StatusCode.Should().Be(expected);
        (await StoredParticipantAsync()).HasPaid.Should().Be(expected == HttpStatusCode.OK);
    }

    [TestMethod]
    [DataRow(Caller.Organizer, HttpStatusCode.OK)]
    [DataRow(Caller.Admin, HttpStatusCode.OK)]
    [DataRow(Caller.Participant, HttpStatusCode.Forbidden)]
    [DataRow(Caller.OtherUser, HttpStatusCode.NotFound)]
    [DataRow(Caller.Anonymous, HttpStatusCode.Unauthorized)]
    public async Task UndoPayment_IsOnlyForThoseWhoManage(Caller caller, HttpStatusCode expected)
    {
        var path = $"/api/matches/{_matchId}/participants/{_participantId}/pay";
        (await _organizer.Client.PostAsync(path, null)).StatusCode.Should().Be(HttpStatusCode.OK);

        var response = await ClientOf(caller).DeleteAsync(path);

        response.StatusCode.Should().Be(expected);
        (await StoredParticipantAsync()).HasPaid.Should().Be(expected != HttpStatusCode.OK);
    }

    [TestMethod]
    public async Task UndoPayment_FailsWithoutAPaymentOfThatMatch()
    {
        var otherMatchId = (await CreateMatchAsync(_organizer)).GetProperty("id").GetGuid();
        var organizer = _organizer.Client;

        var notPaid = await organizer.DeleteAsync($"/api/matches/{_matchId}/participants/{_participantId}/pay");
        var unknown = await organizer.DeleteAsync($"/api/matches/{_matchId}/participants/{Guid.NewGuid()}/pay");
        await organizer.PostAsync($"/api/matches/{_matchId}/participants/{_participantId}/pay", null);
        var otherMatch = await organizer.DeleteAsync($"/api/matches/{otherMatchId}/participants/{_participantId}/pay");

        notPaid.StatusCode.Should().Be(HttpStatusCode.Conflict);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        otherMatch.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await StoredParticipantAsync()).HasPaid.Should().BeTrue();
    }

    [TestMethod]
    public async Task Create_IgnoresTheOrganizerSentInTheBody()
    {
        var match = await CreateMatchAsync(_organizer, organizerIdInBody: _otherUser.UserId);

        match.GetProperty("organizerId").GetGuid().Should().Be(_organizer.UserId);
    }

    [TestMethod]
    public async Task Create_WithoutLogin_IsUnauthorized()
    {
        var response = await ClientOf(Caller.Anonymous).PostAsJsonAsync("/api/matches", NewMatch(null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [TestMethod]
    public async Task Join_IsLimitedToThoseWhoCanView()
    {
        var matchId = (await CreateMatchAsync(_organizer)).GetProperty("id").GetGuid();

        var otherUser = await _otherUser.Client.PostAsync($"/api/matches/{matchId}/join", null);
        var organizer = await _organizer.Client.PostAsync($"/api/matches/{matchId}/join", null);

        otherUser.StatusCode.Should().Be(HttpStatusCode.NotFound);
        organizer.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [TestMethod]
    public async Task MatchWithoutOrganizer_IsReachableOnlyByAdmin()
    {
        var match = new Match { Location = "Old match", Date = DateTime.UtcNow.AddDays(7), FieldCost = 2000, MaxPlayers = 10 };
        await WithDatabaseAsync(async database =>
        {
            database.Matches.Add(match);
            await database.SaveChangesAsync();
        });
        await AddParticipantAsync(match.Id, _participant);

        (await _admin.Client.GetAsync($"/api/matches/{match.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _participant.Client.GetAsync($"/api/matches/{match.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ListedMatchIdsAsync(Caller.Admin)).Should().Contain(match.Id);
        (await ListedMatchIdsAsync(Caller.Participant)).Should().NotContain(match.Id);
    }

    private static HttpClient ClientOf(Caller caller) => caller switch
    {
        Caller.Organizer => _organizer.Client,
        Caller.Admin => _admin.Client,
        Caller.Participant => _participant.Client,
        Caller.OtherUser => _otherUser.Client,
        _ => CreateAnonymousClient()
    };

    private static object NewMatch(Guid? organizerId) => new
    {
        location = "API test field",
        date = DateTime.UtcNow.AddDays(7),
        fieldCost = 2000,
        maxPlayers = 10,
        organizerId
    };

    private static async Task<JsonElement> CreateMatchAsync(TestUser user, Guid? organizerIdInBody = null) =>
        await ReadAsync<JsonElement>(await user.Client.PostAsJsonAsync("/api/matches", NewMatch(organizerIdInBody)));

    private static async Task<List<Guid>> ListedMatchIdsAsync(Caller caller)
    {
        var matches = await ReadAsync<JsonElement>(await ClientOf(caller).GetAsync("/api/matches"));
        return matches.EnumerateArray().Select(match => match.GetProperty("id").GetGuid()).ToList();
    }

    private static async Task<Guid> AddParticipantAsync(Guid matchId, TestUser user)
    {
        var participant = new MatchParticipant { MatchId = matchId, PlayerProfileId = user.ProfileId };
        await WithDatabaseAsync(async database =>
        {
            database.MatchParticipants.Add(participant);
            await database.SaveChangesAsync();
        });
        return participant.Id;
    }

    private async Task<MatchParticipant> StoredParticipantAsync()
    {
        MatchParticipant? stored = null;
        await WithDatabaseAsync(async database =>
            stored = await database.MatchParticipants.SingleAsync(participant => participant.Id == _participantId));
        return stored!;
    }
}
