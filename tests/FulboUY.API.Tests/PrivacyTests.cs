using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using FulboUY.API.DTOs.Match;
using Microsoft.EntityFrameworkCore;

namespace FulboUY.API.Tests;

/// <summary>Nobody's data is stored before they accept the current privacy notice, and the acceptance is kept as proof.</summary>
[TestClass]
public class PrivacyTests
{
    [TestInitialize]
    public void Initialize() => TestApi.SkipWithoutDatabase();

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("2020-01-01")]
    public async Task Register_WithoutTheCurrentNotice_StoresNothing(string? privacyVersion)
    {
        var email = NewEmail();

        var response = await TestApi.CreateAnonymousClient().PostAsJsonAsync(
            "/api/auth/register", new { email, password = "api-tests-only-password", privacyVersion });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("privacidad");
        await TestApi.WithDatabaseAsync(async database =>
            (await database.Users.AnyAsync(user => user.Email == email)).Should().BeFalse());
    }

    [TestMethod]
    public async Task Register_KeepsWhatWasAcceptedAndWhen()
    {
        var email = NewEmail();

        var response = await TestApi.CreateAnonymousClient().PostAsJsonAsync(
            "/api/auth/register", new { email, password = "api-tests-only-password", privacyVersion = TestApi.PrivacyVersion });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        await TestApi.WithDatabaseAsync(async database =>
        {
            var user = await database.Users.SingleAsync(user => user.Email == email);
            user.PrivacyVersion.Should().Be(TestApi.PrivacyVersion);
            user.PrivacyAcceptedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        });
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("2020-01-01")]
    public async Task Guest_WithoutTheCurrentNotice_StoresNothing(string? privacyVersion)
    {
        var (matchId, token) = await TestApi.CreateInvitationAsync();

        var response = await TestApi.CreateAnonymousClient().PostAsJsonAsync(
            $"/api/invitations/{token}/guests", new { name = "Ana", privacyVersion });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("privacidad");
        await TestApi.WithDatabaseAsync(async database =>
            (await database.MatchParticipants.AnyAsync(participant => participant.MatchId == matchId)).Should().BeFalse());
    }

    [TestMethod]
    public async Task Guest_KeepsWhatWasAcceptedAndWhen()
    {
        var (_, token) = await TestApi.CreateInvitationAsync();

        var joined = await TestApi.ReadAsync<MatchParticipantResponse>(await TestApi.CreateAnonymousClient().PostAsJsonAsync(
            $"/api/invitations/{token}/guests", new { name = "Ana", privacyVersion = TestApi.PrivacyVersion }));

        await TestApi.WithDatabaseAsync(async database =>
        {
            var guest = await database.MatchParticipants.SingleAsync(participant => participant.Id == joined.Id);
            guest.PrivacyVersion.Should().Be(TestApi.PrivacyVersion);
            guest.PrivacyAcceptedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        });
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";
}
