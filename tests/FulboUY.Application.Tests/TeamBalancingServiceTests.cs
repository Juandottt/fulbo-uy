using FluentAssertions;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Services;
using FulboUY.Domain.Entities;
using FulboUY.Domain.Enums;
using Moq;

namespace FulboUY.Application.Tests;

[TestClass]
public class TeamBalancingServiceTests
{
    private readonly Mock<IMatchRepository> _matchRepository = new();
    private readonly Mock<IMatchParticipantRepository> _participantRepository = new();

    public TeamBalancingServiceTests() => _matchRepository.RunLockedActions();

    [TestMethod]
    public async Task BalanceTeams_ShouldFail_WhenMatchNotFull()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var match = TestData.CreateMatch(id: matchId, status: MatchStatus.Open);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);

        var service = CreateService();

        // Act
        var act = () => service.BalanceTeamsAsync(matchId, TestData.Admin);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _participantRepository.Verify(repository => repository.UpdateAsync(It.IsAny<MatchParticipant>()), Times.Never);
    }

    [TestMethod]
    public async Task BalanceTeams_ShouldSucceed_WhenValid()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var match = CreateFullMatchWithFourParticipants(matchId);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);
        _participantRepository
            .Setup(repository => repository.UpdateAsync(It.IsAny<MatchParticipant>()))
            .ReturnsAsync((MatchParticipant participant) => participant);

        var service = CreateService();

        // Act
        var result = await service.BalanceTeamsAsync(matchId, TestData.Admin);

        // Assert
        result.Team1.Players.Should().HaveCount(2);
        result.Team2.Players.Should().HaveCount(2);
        _participantRepository.Verify(repository => repository.UpdateAsync(It.IsAny<MatchParticipant>()), Times.Exactly(4));
    }

    [TestMethod]
    public async Task BalanceTeams_ShouldReturnBalancedTeams()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var match = CreateFullMatchWithFourParticipants(matchId);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);
        _participantRepository
            .Setup(repository => repository.UpdateAsync(It.IsAny<MatchParticipant>()))
            .ReturnsAsync((MatchParticipant participant) => participant);

        var service = CreateService();

        // Act
        var result = await service.BalanceTeamsAsync(matchId, TestData.Admin);

        // Assert
        result.Team1.AverageSkill.Should().Be(6.5);
        result.Team2.AverageSkill.Should().Be(6.5);
        result.SkillDifference.Should().Be(0);
    }

    [TestMethod]
    public async Task BalanceTeams_ShouldBeForbidden_WhenCallerOnlyParticipates()
    {
        // Arrange
        var match = CreateFullMatchWithFourParticipants(Guid.NewGuid());
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);
        var participant = TestData.Player(match.Participants.First().PlayerProfile!.UserId);

        // Act
        var act = () => CreateService().BalanceTeamsAsync(match.Id, participant);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _participantRepository.Verify(repository => repository.UpdateAsync(It.IsAny<MatchParticipant>()), Times.Never);
    }

    [TestMethod]
    public async Task GetTeams_ShouldFailAsNotFound_WhenCallerCannotView()
    {
        // Arrange
        var match = CreateFullMatchWithFourParticipants(Guid.NewGuid());
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);

        // Act
        var act = () => CreateService().GetTeamsAsync(match.Id, TestData.Player());

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [TestMethod]
    public async Task BalanceTeams_ShouldFail_WhenAGuestHasNoLevel()
    {
        var match = TestData.CreateMatch(status: MatchStatus.Full, participants:
            [TestData.CreateGuest("Ana", 5), TestData.CreateGuest("Beto"), TestData.CreateParticipant()]);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);

        var act = () => CreateService().BalanceTeamsAsync(match.Id, TestData.Admin);

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*Beto*");
        _participantRepository.Verify(repository => repository.UpdateAsync(It.IsAny<MatchParticipant>()), Times.Never);
    }

    [TestMethod]
    public async Task BalanceTeams_ShouldPreferTheOrganizersLevelOverTheProfile()
    {
        var rated = TestData.CreateParticipant(profile: TestData.CreateProfile(speed: 10, defense: 10, passing: 10, shooting: 10));
        rated.Level = 2;
        var match = TestData.CreateMatch(status: MatchStatus.Full, participants: [rated, TestData.CreateGuest("Ana", 6)]);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);

        var result = await CreateService().BalanceTeamsAsync(match.Id, TestData.Admin);

        new[] { result.Team1.AverageSkill, result.Team2.AverageSkill }.Should().BeEquivalentTo([2.0, 6.0]);
    }

    [TestMethod]
    public async Task BalanceTeams_ShouldFail_WhenAPlayerOnlyHasTheirOwnRatings()
    {
        var match = CreateFullMatch(5, 5);
        match.Participants.Add(TestData.CreateParticipant(profile: TestData.CreateProfile(name: "Carla")));

        var act = () => CreateService().BalanceTeamsAsync(match.Id, TestData.Admin);

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*Carla*");
    }

    /// <summary>The first case is the example in docs/11-roadmap.md; a snake draft alone leaves the second one 4 points apart.</summary>
    [TestMethod]
    [DataRow(new[] { 9, 8, 8, 7, 7, 6, 6, 5, 5, 4, 4, 3, 3, 2 }, 1)]
    [DataRow(new[] { 10, 7, 6, 6, 6, 5, 5, 3, 3, 1 }, 0)]
    public async Task BalanceTeams_ShouldLeaveTheSmallestDifferenceBetweenTeamSums(int[] levels, int expected)
    {
        var match = CreateFullMatch(levels);

        var result = await CreateService().BalanceTeamsAsync(match.Id, TestData.Admin);

        DifferenceBetweenSums(match).Should().Be(expected);
        result.SkillDifference.Should().Be(expected);
    }

    [TestMethod]
    public async Task BalanceTeams_ShouldNeverBeWorseThanASnakeDraft()
    {
        var random = new Random(20261222);
        for (var round = 0; round < 500; round++)
        {
            var levels = Enumerable.Range(0, random.Next(2, 23)).Select(_ => random.Next(1, 11)).ToArray();
            var match = CreateFullMatch(levels);

            await CreateService().BalanceTeamsAsync(match.Id, TestData.Admin);

            var input = string.Join(",", levels);
            var team1 = match.Participants.Count(p => p.TeamNumber == 1);
            var team2 = match.Participants.Count(p => p.TeamNumber == 2);
            (team1 + team2).Should().Be(levels.Length, "nobody is left without a team in {0}", input);
            Math.Abs(team1 - team2).Should().Be(levels.Length % 2, "both teams have the same size in {0}", input);
            DifferenceBetweenSums(match).Should().BeLessThanOrEqualTo(SnakeDraftDifference(levels), "of {0}", input);
        }
    }

    [TestMethod]
    public async Task BalanceTeams_ShouldGiveTheSameTeams_WhenRepeatedWithTiedLevels()
    {
        var match = CreateFullMatch(5, 5, 5, 5, 5, 5);

        var first = await CreateService().BalanceTeamsAsync(match.Id, TestData.Admin);
        match.Participants = match.Participants.Reverse().ToList();
        var second = await CreateService().BalanceTeamsAsync(match.Id, TestData.Admin);

        second.Team1.Players.Select(p => p.Id).Should().BeEquivalentTo(first.Team1.Players.Select(p => p.Id));
    }

    private FulboUY.Domain.Entities.Match CreateFullMatch(params int[] levels)
    {
        var match = TestData.CreateMatch(
            status: MatchStatus.Full, participants: levels.Select((level, i) => TestData.CreateGuest($"Guest {i}", level)));
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);
        return match;
    }

    private static int DifferenceBetweenSums(FulboUY.Domain.Entities.Match match) =>
        Math.Abs(match.Participants.Sum(p => p.TeamNumber == 1 ? p.Level!.Value : -p.Level!.Value));

    private static int SnakeDraftDifference(int[] levels) =>
        Math.Abs(levels.OrderByDescending(level => level).Select((level, i) => i % 4 is 0 or 3 ? level : -level).Sum());

    [TestMethod]
    public async Task SwapPlayers_KeepsTheProposal_SoTheChangeCanBeMeasured()
    {
        var one = TestData.CreateGuest("Ana", level: 8);
        var two = TestData.CreateGuest("Beto", level: 5);
        (one.TeamNumber, one.ProposedTeamNumber) = (1, 1);
        (two.TeamNumber, two.ProposedTeamNumber) = (2, 2);
        var match = TestData.CreateMatch(status: MatchStatus.Full, participants: [one, two]);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(match.Id)).ReturnsAsync(match);

        var swapped = await CreateService().SwapPlayersAsync(match.Id, one.Id, two.Id, TestData.Admin);
        var undone = await CreateService().SwapPlayersAsync(match.Id, one.Id, two.Id, TestData.Admin);

        (swapped.Team1.TotalSkill, swapped.Team2.TotalSkill, swapped.ModifiedByOrganizer).Should().Be((5, 8, true));
        (undone.Team1.TotalSkill, undone.Team2.TotalSkill, undone.ModifiedByOrganizer).Should().Be((8, 5, false));
    }

    private TeamBalancingService CreateService()
    {
        return new TeamBalancingService(_matchRepository.Object, _participantRepository.Object);
    }

    private static FulboUY.Domain.Entities.Match CreateFullMatchWithFourParticipants(Guid matchId)
    {
        var participants = new[]
        {
            CreateParticipantWithAverageSkill(matchId, 10),
            CreateParticipantWithAverageSkill(matchId, 9),
            CreateParticipantWithAverageSkill(matchId, 4),
            CreateParticipantWithAverageSkill(matchId, 3)
        };

        return TestData.CreateMatch(
            id: matchId,
            status: MatchStatus.Full,
            maxPlayers: 4,
            organizerId: Guid.NewGuid(),
            participants: participants);
    }

    private static MatchParticipant CreateParticipantWithAverageSkill(Guid matchId, int skill)
    {
        var profile = TestData.CreateProfile(speed: skill, defense: skill, passing: skill, shooting: skill);
        var participant = TestData.CreateParticipant(matchId: matchId, profile: profile);
        participant.Level = skill;
        return participant;
    }
}
