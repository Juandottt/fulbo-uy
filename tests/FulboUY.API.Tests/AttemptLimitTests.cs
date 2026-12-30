using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using FulboUY.API.Configuration;

namespace FulboUY.API.Tests;

/// <summary>
/// The real limits, with the address of each visitor arriving as Azure App Service sends it. Each
/// test starts its own copy of the API, so the counters begin at zero.
/// </summary>
[TestClass]
public class AttemptLimitTests
{
    private const string Phone = "203.0.113.7:51234";
    private const string OtherPhone = "203.0.113.8:40000";
    private static readonly AttemptLimits Limits = new();

    [TestInitialize]
    public void Initialize() => TestApi.SkipWithoutDatabase();

    [TestMethod]
    public async Task Login_IsLimitedPerAddress_AndSaysWhenToTryAgain()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        for (var i = 0; i < Limits.LoginsPer5Minutes; i++)
            (await LoginAsync(client, Phone)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var blocked = await LoginAsync(client, Phone);

        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        blocked.Headers.RetryAfter!.Delta.Should().BeGreaterThan(TimeSpan.Zero).And.BeLessThanOrEqualTo(TimeSpan.FromMinutes(5));
        (await blocked.Content.ReadAsStringAsync()).Should().Contain("message").And.Contain("minuto");
        (await LoginAsync(client, OtherPhone)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [TestMethod]
    public async Task Login_AddressesWrittenByTheVisitor_DoNotAvoidTheLimit()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        for (var i = 0; i < Limits.LoginsPer5Minutes; i++) await LoginAsync(client, $"198.51.100.{i}, {Phone}");

        (await LoginAsync(client, $"198.51.100.250, {Phone}")).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [TestMethod]
    public async Task Login_OutsideAppService_IgnoresTheHeader()
    {
        await using var api = TestApi.WithRealLimits(onAppService: false);
        var client = api.CreateClient();
        for (var i = 0; i < Limits.LoginsPer5Minutes; i++) await LoginAsync(client, $"198.51.100.{i}");

        (await LoginAsync(client, "198.51.100.250")).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [TestMethod]
    public async Task Login_Ipv6AddressesOfTheSameNetwork_CountTogether()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        for (var i = 0; i < Limits.LoginsPer5Minutes; i++) await LoginAsync(client, $"[2001:db8:1:2::{i:x}]:443");

        (await LoginAsync(client, "[2001:db8:1:2:ffff::1]:443")).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await LoginAsync(client, "[2001:db8:1:3::1]:443")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [TestMethod]
    public async Task Register_IsLimitedPerAddress()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        // Empty requests count too, and they are quicker than creating accounts.
        for (var i = 0; i < Limits.RegistrationsPerHour; i++)
            (await SendAsync(client, "/api/auth/register", new { }, Phone)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await SendAsync(client, "/api/auth/register", new { }, Phone)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await SendAsync(client, "/api/auth/register", new { }, OtherPhone)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task PasswordChecks_HaveATotalLimit_ThatDoesNotStopTheRest()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        var (_, token) = await TestApi.CreateInvitationAsync();
        // Empty requests count too, and they are quicker than checking a password.
        for (var i = 0; i < Limits.PasswordsPer5Minutes; i++)
            (await SendAsync(client, "/api/auth/login", new { }, $"198.51.{i / 250}.{i % 250}:1000"))
                .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await LoginAsync(client, Phone)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await JoinAsync(client, token, "Ana", Phone)).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [TestMethod]
    public async Task OneBlockedAddress_DoesNotUseUpTheTotalOfTheOthers()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        for (var i = 0; i < Limits.PasswordsPer5Minutes + 1; i++) await LoginAsync(client, Phone);

        (await LoginAsync(client, OtherPhone)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [TestMethod]
    public async Task AFullGroupOnTheSameWifi_CanJoinEvenWithMistakes()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        var (_, token) = await TestApi.CreateInvitationAsync(maxPlayers: 22);

        for (var i = 1; i <= 22; i++)
        {
            (await JoinAsync(client, token, " ", Phone)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await JoinAsync(client, token, $"Jugador {i}", Phone)).StatusCode.Should().Be(HttpStatusCode.Created);
        }
    }

    [TestMethod]
    public async Task Joining_IsLimitedPerAddress()
    {
        await using var api = TestApi.WithRealLimits();
        var client = api.CreateClient();
        for (var i = 0; i < Limits.JoinsPer5Minutes; i++)
            (await JoinAsync(client, Guid.NewGuid(), "Ana", Phone)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await JoinAsync(client, Guid.NewGuid(), "Ana", Phone)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await JoinAsync(client, Guid.NewGuid(), "Ana", OtherPhone)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string address) =>
        SendAsync(client, "/api/auth/login", new { email = "nobody@example.com", password = "wrong" }, address);

    private static Task<HttpResponseMessage> JoinAsync(HttpClient client, Guid token, string name, string address) =>
        SendAsync(client, $"/api/invitations/{token}/guests", new { name, privacyVersion = TestApi.PrivacyVersion }, address);

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string path, object body, string address)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", address);
        return client.SendAsync(request);
    }
}
