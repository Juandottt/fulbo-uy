using FluentAssertions;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Privacy;
using FulboUY.Application.Services;
using FulboUY.Domain.Entities;
using FulboUY.Domain.Enums;
using Moq;
using Match = FulboUY.Domain.Entities.Match;

namespace FulboUY.Application.Tests;

[TestClass]
public class InvitationServiceTests
{
    private readonly Mock<IInviteLinkRepository> _linkRepository = new();
    private readonly Mock<IMatchRepository> _matchRepository = new();
    private readonly Mock<IMatchParticipantRepository> _participantRepository = new();
    private readonly Mock<IPlayerProfileRepository> _profileRepository = new();

    public InvitationServiceTests()
    {
        _matchRepository.RunLockedActions();
        _linkRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<InviteLink>()))
            .ReturnsAsync((InviteLink link) => link);
        _participantRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<MatchParticipant>()))
            .ReturnsAsync((MatchParticipant participant) => participant);
    }

    [TestMethod]
    public async Task GetOrCreateLink_ShouldCreateALinkThatExpiresWithTheMatch()
    {
        var match = Store(TestData.CreateMatch(organizerId: Guid.NewGuid()));

        var link = await CreateService().GetOrCreateLinkAsync(match.Id, TestData.Player(match.OrganizerId));

        link.Token.Should().NotBeEmpty();
        link.ExpiresAt.Should().Be(match.Date);
        _linkRepository.Verify(repository => repository.CreateAsync(It.Is<InviteLink>(l => l.MatchId == match.Id)), Times.Once);
    }

    [TestMethod]
    public async Task GetOrCreateLink_ShouldReuseTheActiveLink()
    {
        var match = Store(TestData.CreateMatch(organizerId: Guid.NewGuid()));
        var active = StoreLink(match);

        var link = await CreateService().GetOrCreateLinkAsync(match.Id, TestData.Player(match.OrganizerId));

        link.Token.Should().Be(active.Token);
        _linkRepository.Verify(repository => repository.CreateAsync(It.IsAny<InviteLink>()), Times.Never);
    }

    [TestMethod]
    public async Task GetOrCreateLink_ShouldFail_WhenTheMatchTakesNoMorePlayers()
    {
        var full = Store(TestData.CreateMatch(status: MatchStatus.Full));
        var past = Store(TestData.CreateMatch(date: DateTime.UtcNow.AddHours(-1)));

        foreach (var match in new[] { full, past })
        {
            var act = () => CreateService().GetOrCreateLinkAsync(match.Id, TestData.Admin);
            await act.Should().ThrowAsync<InvalidOperationException>();
        }
        _linkRepository.Verify(repository => repository.CreateAsync(It.IsAny<InviteLink>()), Times.Never);
    }

    [TestMethod]
    public async Task LinkManagement_ShouldBeForbidden_WhenCallerOnlyParticipates()
    {
        var userId = Guid.NewGuid();
        var match = Store(TestData.CreateMatch(
            organizerId: Guid.NewGuid(),
            participants: [TestData.CreateParticipant(profile: TestData.CreateProfile(userId: userId))]));
        var caller = TestData.Player(userId);
        var service = CreateService();

        await FluentActions.Awaiting(() => service.GetOrCreateLinkAsync(match.Id, caller)).Should().ThrowAsync<UnauthorizedAccessException>();
        await FluentActions.Awaiting(() => service.GetActiveLinkAsync(match.Id, caller)).Should().ThrowAsync<UnauthorizedAccessException>();
        await FluentActions.Awaiting(() => service.DeactivateLinkAsync(match.Id, caller)).Should().ThrowAsync<UnauthorizedAccessException>();
        _linkRepository.Verify(repository => repository.RevokeAllAsync(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public async Task DeactivateLink_ShouldRevokeTheLinksOfTheMatch()
    {
        var match = Store(TestData.CreateMatch(organizerId: Guid.NewGuid()));

        await CreateService().DeactivateLinkAsync(match.Id, TestData.Player(match.OrganizerId));

        _linkRepository.Verify(repository => repository.RevokeAllAsync(match.Id), Times.Once);
    }

    [TestMethod]
    public async Task GetInvitation_ShouldDescribeTheMatch()
    {
        var match = Store(TestData.CreateMatch(participants: [TestData.CreateGuest("Ana")]));

        var invitation = await CreateService().GetInvitationAsync(StoreLink(match).Token);

        invitation.Location.Should().Be(match.Location);
        invitation.Date.Should().Be(match.Date);
        invitation.MaxPlayers.Should().Be(match.MaxPlayers);
        invitation.ParticipantCount.Should().Be(1);
    }

    [TestMethod]
    [DataRow("unknown")]
    [DataRow("revoked")]
    [DataRow("expired")]
    public async Task Link_ShouldFailAsNotFound_WhenItIsNotActive(string reason)
    {
        var link = StoreLink(Store(TestData.CreateMatch()));
        link.IsRevoked = reason == "revoked";
        if (reason == "expired") link.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        var token = reason == "unknown" ? Guid.NewGuid() : link.Token;
        var service = CreateService();

        await FluentActions.Awaiting(() => service.GetInvitationAsync(token)).Should().ThrowAsync<KeyNotFoundException>();
        await FluentActions.Awaiting(() => service.JoinAsGuestAsync(token, "Ana", PrivacyNotice.CurrentVersion)).Should().ThrowAsync<KeyNotFoundException>();
        await FluentActions.Awaiting(() => service.JoinAsPlayerAsync(token, Guid.NewGuid())).Should().ThrowAsync<KeyNotFoundException>();
        VerifyNobodyJoined();
    }

    [TestMethod]
    public async Task Link_ShouldBeClosed_WhenTheMatchIsFull()
    {
        var token = StoreLink(Store(TestData.CreateMatch(status: MatchStatus.Full))).Token;
        var service = CreateService();

        await FluentActions.Awaiting(() => service.GetInvitationAsync(token)).Should().ThrowAsync<InvalidOperationException>();
        await FluentActions.Awaiting(() => service.JoinAsGuestAsync(token, "Ana", PrivacyNotice.CurrentVersion)).Should().ThrowAsync<InvalidOperationException>();
        VerifyNobodyJoined();
    }

    [TestMethod]
    public async Task JoinAsGuest_ShouldNeedOnlyAName()
    {
        var match = Store(TestData.CreateMatch());

        var result = await CreateService().JoinAsGuestAsync(StoreLink(match).Token, "  Ana  ", PrivacyNotice.CurrentVersion);

        result.PlayerName.Should().Be("Ana");
        result.MatchId.Should().Be(match.Id);
        result.UserId.Should().BeNull();
        result.PlayerProfileId.Should().BeNull();
        _participantRepository.Verify(repository => repository.CreateAsync(It.Is<MatchParticipant>(
            participant => participant.GuestName == "Ana" && participant.Level == null)), Times.Once);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow(null)]
    public async Task JoinAsGuest_ShouldFail_WhenTheNameIsBlank(string? name)
    {
        var token = StoreLink(Store(TestData.CreateMatch())).Token;

        var act = () => CreateService().JoinAsGuestAsync(token, name, PrivacyNotice.CurrentVersion);

        await act.Should().ThrowAsync<ArgumentException>();
        VerifyNobodyJoined();
    }

    [TestMethod]
    [DataRow("ana")]
    [DataRow(TestData.PlayerName)]
    public async Task JoinAsGuest_ShouldFail_WhenTheNameIsAlreadyInTheMatch(string name)
    {
        var token = StoreLink(Store(TestData.CreateMatch(
            participants: [TestData.CreateGuest("Ana"), TestData.CreateParticipant()]))).Token;

        var act = () => CreateService().JoinAsGuestAsync(token, name, PrivacyNotice.CurrentVersion);

        await act.Should().ThrowAsync<InvalidOperationException>();
        VerifyNobodyJoined();
    }

    [TestMethod]
    public async Task JoinAsGuest_ShouldCloseTheMatch_WhenItTakesTheLastSpot()
    {
        var match = Store(TestData.CreateMatch());
        _participantRepository.Setup(repository => repository.CountByMatchIdAsync(match.Id)).ReturnsAsync(match.MaxPlayers);

        await CreateService().JoinAsGuestAsync(StoreLink(match).Token, "Ana", PrivacyNotice.CurrentVersion);

        match.Status.Should().Be(MatchStatus.Full);
        _matchRepository.Verify(repository => repository.UpdateAsync(match), Times.Once);
    }

    [TestMethod]
    public async Task JoinAsPlayer_ShouldUseTheProfileOfTheUser()
    {
        var profile = TestData.CreateProfile();
        _profileRepository.Setup(repository => repository.GetByUserIdAsync(profile.UserId)).ReturnsAsync(profile);
        var match = Store(TestData.CreateMatch(organizerId: Guid.NewGuid()));

        var result = await CreateService().JoinAsPlayerAsync(StoreLink(match).Token, profile.UserId);

        result.PlayerProfileId.Should().Be(profile.Id);
        result.UserId.Should().Be(profile.UserId);
        result.PlayerName.Should().Be(profile.Name);
    }

    private Match Store(Match match)
    {
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);
        return match;
    }

    private InviteLink StoreLink(Match match)
    {
        var link = new InviteLink { MatchId = match.Id, ExpiresAt = match.Date };
        _linkRepository.Setup(repository => repository.GetByTokenAsync(link.Token)).ReturnsAsync(link);
        _linkRepository.Setup(repository => repository.GetActiveByMatchIdAsync(match.Id)).ReturnsAsync(link);
        return link;
    }

    private void VerifyNobodyJoined() =>
        _participantRepository.Verify(repository => repository.CreateAsync(It.IsAny<MatchParticipant>()), Times.Never);

    private InvitationService CreateService() => new(
        _linkRepository.Object, _matchRepository.Object, _participantRepository.Object, _profileRepository.Object);
}
