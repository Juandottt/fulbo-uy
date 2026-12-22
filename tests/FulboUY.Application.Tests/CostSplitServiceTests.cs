using FluentAssertions;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Services;
using FulboUY.Domain.Entities;
using Moq;

namespace FulboUY.Application.Tests;

[TestClass]
public class CostSplitServiceTests
{
    private readonly Mock<IMatchRepository> _matchRepository = new();
    private readonly Mock<IMatchParticipantRepository> _participantRepository = new();

    [TestMethod]
    public async Task SplitCost_ShouldFail_WhenNoParticipants()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var match = TestData.CreateMatch(id: matchId, participants: []);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);

        var service = CreateService();

        // Act
        var act = () => service.GetCostSplitAsync(matchId, TestData.Admin);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [TestMethod]
    public async Task SplitCost_ShouldCalculateCorrectly()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var participants = new[]
        {
            TestData.CreateParticipant(matchId: matchId, hasPaid: true),
            TestData.CreateParticipant(matchId: matchId, hasPaid: false),
            TestData.CreateParticipant(matchId: matchId, hasPaid: false)
        };
        var match = TestData.CreateMatch(id: matchId, fieldCost: 3000m, participants: participants);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);

        var service = CreateService();

        // Act
        var result = await service.GetCostSplitAsync(matchId, TestData.Admin);

        // Assert
        result.TotalCost.Should().Be(3000m);
        result.PlayerCount.Should().Be(3);
        result.CostPerPlayer.Should().Be(1000m);
        result.PaidCount.Should().Be(1);
        result.PendingCount.Should().Be(2);
    }

    [TestMethod]
    public async Task ConfirmPayment_ShouldFail_WhenAlreadyPaid()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var participant = TestData.CreateParticipant(matchId: matchId, hasPaid: true);
        var match = TestData.CreateMatch(id: matchId);

        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);
        _participantRepository.Setup(repository => repository.GetByIdAsync(participant.Id)).ReturnsAsync(participant);

        var service = CreateService();

        // Act
        var act = () => service.ConfirmPaymentAsync(matchId, participant.Id, TestData.Admin);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _participantRepository.Verify(repository => repository.UpdateAsync(It.IsAny<MatchParticipant>()), Times.Never);
    }

    [TestMethod]
    public async Task ConfirmPayment_ShouldBeForbidden_WhenCallerOnlyParticipates()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        var participant = TestData.CreateParticipant(matchId: matchId);
        SetupMatchOfAnotherOrganizer(matchId, participant);
        _participantRepository.Setup(repository => repository.GetByIdAsync(participant.Id)).ReturnsAsync(participant);
        _participantRepository.Setup(repository => repository.UpdateAsync(participant)).ReturnsAsync(participant);

        // Act
        var act = () => CreateService().ConfirmPaymentAsync(
            matchId, participant.Id, TestData.Player(participant.PlayerProfile!.UserId));

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        participant.HasPaid.Should().BeFalse();
    }

    [TestMethod]
    public async Task CostAndPaymentStatus_ShouldFailAsNotFound_WhenCallerCannotView()
    {
        // Arrange
        var matchId = Guid.NewGuid();
        SetupMatchOfAnotherOrganizer(matchId, TestData.CreateParticipant(matchId: matchId));
        var service = CreateService();

        // Act
        var costSplit = () => service.GetCostSplitAsync(matchId, TestData.Player());
        var paymentStatus = () => service.GetPaymentStatusAsync(matchId, TestData.Player());

        // Assert
        await costSplit.Should().ThrowAsync<KeyNotFoundException>();
        await paymentStatus.Should().ThrowAsync<KeyNotFoundException>();
    }

    private void SetupMatchOfAnotherOrganizer(Guid matchId, MatchParticipant participant)
    {
        var match = TestData.CreateMatch(id: matchId, organizerId: Guid.NewGuid(), participants: [participant]);
        _matchRepository.Setup(repository => repository.GetByIdWithParticipantsAsync(matchId)).ReturnsAsync(match);
    }

    private CostSplitService CreateService()
    {
        return new CostSplitService(_matchRepository.Object, _participantRepository.Object);
    }
}
