using FluentAssertions;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Services;
using FulboUY.Domain.Entities;
using FulboUY.Domain.Enums;
using Moq;

namespace FulboUY.Application.Tests;

[TestClass]
public class MatchServiceTests
{
    private readonly Mock<IMatchRepository> _matchRepository = new();
    private readonly Mock<IMatchParticipantRepository> _participantRepository = new();
    private readonly Mock<IPlayerProfileRepository> _profileRepository = new();

    public MatchServiceTests() => _matchRepository.RunLockedActions();

    [TestMethod]
    public async Task CreateMatch_ShouldFail_WhenInvalidData()
    {
        // Arrange
        var service = CreateService();
        var organizerId = Guid.NewGuid();
        var pastDate = DateTime.UtcNow.AddDays(-1);

        // Act
        var act = () => service.CreateAsync(organizerId, TestData.MatchLocation, pastDate, TestData.FieldCost, TestData.MaxPlayers);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
        _matchRepository.Verify(repository => repository.CreateAsync(It.IsAny<FulboUY.Domain.Entities.Match>()), Times.Never);
    }

    [TestMethod]
    public async Task CreateMatch_ShouldSucceed_WhenValid()
    {
        // Arrange
        _matchRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<FulboUY.Domain.Entities.Match>()))
            .ReturnsAsync((FulboUY.Domain.Entities.Match match) => match);

        var service = CreateService();
        var organizerId = Guid.NewGuid();
        var futureDate = DateTime.UtcNow.AddDays(3);

        // Act
        var result = await service.CreateAsync(organizerId, TestData.MatchLocation, futureDate, TestData.FieldCost, TestData.MaxPlayers);

        // Assert
        result.OrganizerId.Should().Be(organizerId);
        result.Location.Should().Be(TestData.MatchLocation);
        result.Date.Should().Be(futureDate);
        result.FieldCost.Should().Be(TestData.FieldCost);
        result.MaxPlayers.Should().Be(TestData.MaxPlayers);
        result.Status.Should().Be(MatchStatus.Open.ToString());
    }

    [TestMethod]
    public async Task JoinMatch_ShouldFail_WhenAlreadyJoined()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var profile = TestData.CreateProfile(userId: userId);
        var match = TestData.CreateMatch(id: matchId, organizerId: userId);

        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);
        _profileRepository.Setup(repository => repository.GetByUserIdAsync(userId)).ReturnsAsync(profile);
        _participantRepository.Setup(repository => repository.ExistsAsync(matchId, profile.Id)).ReturnsAsync(true);

        var service = CreateService();

        // Act
        var act = () => service.JoinMatchAsync(matchId, TestData.Player(userId));

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _participantRepository.Verify(repository => repository.CreateAsync(It.IsAny<MatchParticipant>()), Times.Never);
    }

    [TestMethod]
    public async Task JoinMatch_ShouldFail_WhenMatchIsFull()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var match = TestData.CreateMatch(id: matchId, status: MatchStatus.Full, organizerId: userId);

        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);

        var service = CreateService();

        // Act
        var act = () => service.JoinMatchAsync(matchId, TestData.Player(userId));

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _profileRepository.Verify(repository => repository.GetByUserIdAsync(It.IsAny<Guid>()), Times.Never);
    }

    [TestMethod]
    public async Task JoinMatch_ShouldSucceed_WhenValid()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var profile = TestData.CreateProfile(userId: userId);
        var match = TestData.CreateMatch(id: matchId, organizerId: userId);

        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);
        _profileRepository.Setup(repository => repository.GetByUserIdAsync(userId)).ReturnsAsync(profile);
        _participantRepository.Setup(repository => repository.ExistsAsync(matchId, profile.Id)).ReturnsAsync(false);
        _participantRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<MatchParticipant>()))
            .ReturnsAsync((MatchParticipant participant) => participant);
        _participantRepository.Setup(repository => repository.CountByMatchIdAsync(matchId)).ReturnsAsync(1);

        var service = CreateService();

        // Act
        var result = await service.JoinMatchAsync(matchId, TestData.Player(userId));

        // Assert
        result.MatchId.Should().Be(matchId);
        result.UserId.Should().Be(userId);
        result.PlayerProfileId.Should().Be(profile.Id);
        result.PlayerName.Should().Be(profile.Name);
    }

    [TestMethod]
    public async Task GetAllAsync_ShouldReturnCorrectParticipantCount()
    {
        // Arrange
        var match = TestData.CreateMatch(participants:
        [
            TestData.CreateParticipant(),
            TestData.CreateParticipant(),
            TestData.CreateParticipant()
        ]);

        _matchRepository.Setup(repository => repository.GetAllAsync(It.IsAny<Guid?>())).ReturnsAsync([match]);

        var service = CreateService();

        // Act
        var result = await service.GetAllAsync(TestData.Admin);

        // Assert
        result.Single().ParticipantCount.Should().Be(3);
    }

    [TestMethod]
    public async Task GetAllAsync_ShouldReturnOnlyMatchesTheCallerCanView()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var organized = TestData.CreateMatch(organizerId: userId);
        var joined = TestData.CreateMatch(
            organizerId: Guid.NewGuid(),
            participants: [TestData.CreateParticipant(profile: TestData.CreateProfile(userId: userId))]);
        var unrelated = TestData.CreateMatch(organizerId: Guid.NewGuid());
        _matchRepository.Setup(repository => repository.GetAllAsync(It.IsAny<Guid?>())).ReturnsAsync([organized, joined, unrelated]);

        // Act
        var result = await CreateService().GetAllAsync(TestData.Player(userId));

        // Assert
        result.Select(match => match.Id).Should().Equal(organized.Id, joined.Id);
    }

    [TestMethod]
    public async Task GetByIdAsync_ShouldReturnNull_WhenCallerCannotView()
    {
        // Arrange
        var match = TestData.CreateMatch(organizerId: Guid.NewGuid());
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);

        // Act
        var result = await CreateService().GetByIdAsync(match.Id, TestData.Player());

        // Assert
        result.Should().BeNull();
    }

    [TestMethod]
    public async Task GetParticipantsAsync_ShouldFailAsNotFound_WhenCallerCannotView()
    {
        // Arrange
        var match = TestData.CreateMatch(organizerId: Guid.NewGuid());
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);

        // Act
        var act = () => CreateService().GetParticipantsAsync(match.Id, TestData.Player());

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [TestMethod]
    public async Task JoinMatch_ShouldFailAsNotFound_WhenCallerCannotView()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var match = TestData.CreateMatch(organizerId: Guid.NewGuid());
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);
        _profileRepository
            .Setup(repository => repository.GetByUserIdAsync(userId))
            .ReturnsAsync(TestData.CreateProfile(userId: userId));
        _participantRepository
            .Setup(repository => repository.CreateAsync(It.IsAny<MatchParticipant>()))
            .ReturnsAsync((MatchParticipant participant) => participant);

        // Act
        var act = () => CreateService().JoinMatchAsync(match.Id, TestData.Player(userId));

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>();
        _participantRepository.Verify(repository => repository.CreateAsync(It.IsAny<MatchParticipant>()), Times.Never);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(11)]
    public async Task SetParticipantLevel_ShouldFail_WhenOutOfRange(int level)
    {
        var (match, guest) = PrepareMatchWithGuest();

        var act = () => CreateService().SetParticipantLevelAsync(match.Id, guest.Id, level, TestData.Admin);

        await act.Should().ThrowAsync<ArgumentException>();
        guest.Level.Should().BeNull();
    }

    [TestMethod]
    public async Task SetParticipantLevel_ShouldStoreTheLevel_WhenCallerOrganizes()
    {
        var (match, guest) = PrepareMatchWithGuest();

        var result = await CreateService().SetParticipantLevelAsync(
            match.Id, guest.Id, 8, TestData.Player(match.OrganizerId));

        result.Level.Should().Be(8);
        result.PlayerName.Should().Be("Ana");
        _participantRepository.Verify(repository => repository.UpdateAsync(guest), Times.Once);
    }

    [TestMethod]
    public async Task SetParticipantLevel_ShouldBeForbidden_WhenCallerOnlyParticipates()
    {
        var userId = Guid.NewGuid();
        var (match, guest) = PrepareMatchWithGuest(userId);

        var act = () => CreateService().SetParticipantLevelAsync(match.Id, guest.Id, 8, TestData.Player(userId));

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        guest.Level.Should().BeNull();
    }

    [TestMethod]
    public async Task SetParticipantLevel_ShouldFailAsNotFound_WhenParticipantIsNotInTheMatch()
    {
        var (match, _) = PrepareMatchWithGuest();

        var act = () => CreateService().SetParticipantLevelAsync(match.Id, Guid.NewGuid(), 8, TestData.Admin);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [TestMethod]
    public async Task GetParticipants_ShouldShowLevelsOnlyToThoseWhoManage()
    {
        var userId = Guid.NewGuid();
        var (match, guest) = PrepareMatchWithGuest(userId);
        guest.Level = 3;
        _participantRepository.Setup(repository => repository.GetByMatchIdAsync(match.Id)).ReturnsAsync(match.Participants);

        var forOrganizer = await CreateService().GetParticipantsAsync(match.Id, TestData.Player(match.OrganizerId));
        var forParticipant = await CreateService().GetParticipantsAsync(match.Id, TestData.Player(userId));

        forOrganizer.Single(participant => participant.Id == guest.Id).Level.Should().Be(3);
        var guestForParticipant = forParticipant.Single(participant => participant.Id == guest.Id);
        guestForParticipant.Level.Should().BeNull();
        guestForParticipant.PlayerName.Should().Be("Ana");
        guestForParticipant.UserId.Should().BeNull();
    }

    [TestMethod]
    public async Task RemoveParticipant_ReopensTheMatchAndClearsTheTeams()
    {
        var (match, guest) = PrepareMatchWithGuest();
        match.Status = MatchStatus.Full;
        foreach (var participant in match.Participants) participant.TeamNumber = 1;

        await CreateService().RemoveParticipantAsync(match.Id, guest.Id, TestData.Player(match.OrganizerId));

        match.Status.Should().Be(MatchStatus.Open);
        match.Participants.Should().OnlyContain(participant => participant.TeamNumber == 0);
        _participantRepository.Verify(repository => repository.DeleteAsync(guest), Times.Once);
    }

    [TestMethod]
    public async Task RemoveParticipant_ShouldFail_WhenTheyAlreadyPaid()
    {
        var (match, guest) = PrepareMatchWithGuest();
        guest.HasPaid = true;

        var act = () => CreateService().RemoveParticipantAsync(match.Id, guest.Id, TestData.Player(match.OrganizerId));

        await act.Should().ThrowAsync<InvalidOperationException>();
        _participantRepository.Verify(repository => repository.DeleteAsync(It.IsAny<MatchParticipant>()), Times.Never);
    }

    private (FulboUY.Domain.Entities.Match Match, MatchParticipant Guest) PrepareMatchWithGuest(Guid? participantUserId = null)
    {
        var guest = TestData.CreateGuest("Ana");
        var player = TestData.CreateParticipant(profile: TestData.CreateProfile(userId: participantUserId));
        var match = TestData.CreateMatch(organizerId: Guid.NewGuid(), participants: [guest, player]);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);
        _participantRepository
            .Setup(repository => repository.UpdateAsync(It.IsAny<MatchParticipant>()))
            .ReturnsAsync((MatchParticipant participant) => participant);
        return (match, guest);
    }

    private MatchService CreateService()
    {
        return new MatchService(
            _matchRepository.Object,
            _participantRepository.Object,
            _profileRepository.Object);
    }
}
