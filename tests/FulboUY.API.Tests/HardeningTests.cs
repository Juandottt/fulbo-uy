using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using FulboUY.API.Configuration;
using FulboUY.API.DTOs.PlayerProfile;
using FulboUY.Application.Interfaces;
using FulboUY.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace FulboUY.API.Tests;

/// <summary>Problems found in the security review of docs/24-security-audit.md.</summary>
[TestClass]
public class HardeningTests
{
    [TestInitialize]
    public void Initialize() => TestApi.SkipWithoutDatabase();

    [TestMethod]
    [DataRow("/")]
    [DataRow("/join/some-token")]
    [DataRow("/api/matches")]
    public async Task EveryAnswer_LimitsWhatABrowserMayDoWithIt(string path)
    {
        var response = await TestApi.CreateAnonymousClient().GetAsync(path);

        var policy = Header(response, "Content-Security-Policy");
        policy.Should().Contain("default-src 'self'").And.Contain("frame-ancestors 'none'").And.NotContain("unsafe");
        Header(response, "X-Content-Type-Options").Should().Be("nosniff");
        Header(response, "X-Frame-Options").Should().Be("DENY");
        // The address of an invitation is what lets people in, so other sites never receive it.
        Header(response, "Referrer-Policy").Should().Be("no-referrer");
    }

    [TestMethod]
    public async Task ApiAnswers_AreNotStoredByTheBrowser()
    {
        var user = await TestApi.SignUpAsync("Ana");

        var response = await user.Client.GetAsync("/api/players/me");

        response.Headers.CacheControl!.NoStore.Should().BeTrue();
    }

    [TestMethod]
    public async Task OnAppService_TheBrowserIsToldToUseOnlyHttps()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        client.BaseAddress = new Uri("http://fulbouy.test");
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Forwarded-For", "203.0.113.7:51234");
        request.Headers.Add("X-Forwarded-Proto", "https");

        var response = await client.SendAsync(request);

        Header(response, "Strict-Transport-Security").Should().Contain("max-age=");
    }

    [TestMethod]
    public async Task Profile_OfAnotherPlayer_IsNotShown()
    {
        var owner = await TestApi.SignUpAsync("Ana");
        var other = await TestApi.SignUpAsync("Beto");

        var response = await other.Client.GetAsync($"/api/players/{owner.ProfileId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await TestApi.ReadAsync<PlayerProfileResponse>(await owner.Client.GetAsync($"/api/players/{owner.ProfileId}")))
            .Name.Should().Be("Ana");
    }

    [TestMethod]
    public async Task Register_SameEmailAtTheSameTime_CreatesOneAccountAndNeverFails()
    {
        var client = TestApi.CreateAnonymousClient();
        var email = $"{Guid.NewGuid():N}@example.com";

        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => RegisterAsync(client, email, "a-long-password")));

        answers.Count(answer => answer.StatusCode == HttpStatusCode.Created).Should().Be(1);
        answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict).Should().Be(5);
    }

    [TestMethod]
    public async Task CreateProfile_TwiceAtTheSameTime_CreatesOneAndNeverFails()
    {
        var user = await TestApi.SignUpAsync("Ana");
        await TestApi.WithDatabaseAsync(async database =>
        {
            database.PlayerProfiles.Remove((await database.PlayerProfiles.FindAsync(user.ProfileId))!);
            await database.SaveChangesAsync();
        });

        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            user.Client.PostAsJsonAsync("/api/players", new { name = "Ana", speed = 5, defense = 5, passing = 5, shooting = 5 })));

        answers.Count(answer => answer.StatusCode == HttpStatusCode.Created).Should().Be(1);
        answers.Count(answer => answer.StatusCode == HttpStatusCode.Conflict).Should().Be(5);
    }

    [TestMethod]
    public async Task Register_EmailLongerThanTheDatabaseAccepts_IsRejected()
    {
        var response = await RegisterAsync(
            TestApi.CreateAnonymousClient(), new string('a', 260) + "@example.com", "a-long-password");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    [DataRow(73, "a")]
    [DataRow(37, "ñ")]
    public async Task Register_PasswordThatBCryptWouldCut_IsRejected(int length, string character)
    {
        var password = string.Concat(Enumerable.Repeat(character, length));

        var response = await RegisterAsync(TestApi.CreateAnonymousClient(), $"{Guid.NewGuid():N}@example.com", password);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString().Should().Contain("contraseña");
    }

    [TestMethod]
    public async Task CreateMatch_CostThatDoesNotFitInTheDatabase_IsRejected()
    {
        var user = await TestApi.SignUpAsync("Ana");

        var response = await user.Client.PostAsJsonAsync("/api/matches", new
        {
            location = "Cancha", date = DateTime.UtcNow.AddDays(1), fieldCost = 100_000_000m, maxPlayers = 10
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Matches_OfOtherPeople_AreNotEvenReadFromTheDatabase()
    {
        var (matchId, _) = await TestApi.CreateInvitationAsync();
        var stranger = await TestApi.SignUpAsync("Beto");

        IEnumerable<Match> read = [];
        await TestApi.WithServicesAsync(async services =>
            read = await services.GetRequiredService<IMatchRepository>().GetAllAsync(visibleTo: stranger.UserId));

        read.Should().NotContain(match => match.Id == matchId);
    }

    [TestMethod]
    public async Task AnyRequest_IsLimitedPerAddress()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        var limit = new AttemptLimits().RequestsPerMinute;
        for (var i = 0; i < limit; i++)
            (await GetAsync(client, "/api/unknown", "203.0.113.7")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await GetAsync(client, $"/api/invitations/{Guid.NewGuid()}", "203.0.113.7"))
            .StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await GetAsync(client, "/api/unknown", "203.0.113.8")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await GetAsync(client, "/", "203.0.113.7")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/register", new { email, password, privacyVersion = TestApi.PrivacyVersion });

    private static Task<HttpResponseMessage> GetAsync(HttpClient client, string path, string address)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Forwarded-For", address);
        return client.SendAsync(request);
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : "";
}
