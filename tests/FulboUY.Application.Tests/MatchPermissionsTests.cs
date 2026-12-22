using FluentAssertions;
using FulboUY.Application.Permissions;

namespace FulboUY.Application.Tests;

[TestClass]
public class MatchPermissionsTests
{
    private static readonly Guid OrganizerId = Guid.NewGuid();
    private static readonly Guid ParticipantId = Guid.NewGuid();

    [TestMethod]
    public void Organizer_CanViewAndManage() =>
        AssertAccess(OrganizerId, TestData.Player(OrganizerId), canView: true, canManage: true);

    [TestMethod]
    public void Admin_CanViewAndManage() =>
        AssertAccess(OrganizerId, TestData.Admin, canView: true, canManage: true);

    [TestMethod]
    public void Participant_CanViewButNotManage() =>
        AssertAccess(OrganizerId, TestData.Player(ParticipantId), canView: true, canManage: false);

    [TestMethod]
    public void OtherUser_CanNeitherViewNorManage() =>
        AssertAccess(OrganizerId, TestData.Player(), canView: false, canManage: false);

    [TestMethod]
    public void MatchWithoutOrganizer_IsOnlyForAdmin()
    {
        AssertAccess(null, TestData.Admin, canView: true, canManage: true);
        AssertAccess(null, TestData.Player(ParticipantId), canView: false, canManage: false);
        AssertAccess(null, TestData.Player(), canView: false, canManage: false);
    }

    private static void AssertAccess(Guid? organizerId, MatchCaller caller, bool canView, bool canManage)
    {
        var profile = TestData.CreateProfile(userId: ParticipantId);
        var match = TestData.CreateMatch(
            organizerId: organizerId,
            participants: [TestData.CreateParticipant(profile: profile)]);

        MatchPermissions.CanView(match, caller).Should().Be(canView);
        MatchPermissions.CanManage(match, caller).Should().Be(canManage);
    }
}
