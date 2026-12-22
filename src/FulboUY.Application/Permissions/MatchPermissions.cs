using FulboUY.Domain.Entities;

namespace FulboUY.Application.Permissions;

/// <summary>
/// Who can see and who can manage a match. The match must be loaded with its participants and
/// their profiles. A match without organizer is reachable only by an Admin.
/// </summary>
public static class MatchPermissions
{
    public static bool CanView(Match match, MatchCaller caller) =>
        CanManage(match, caller) ||
        (match.OrganizerId != null &&
         match.Participants.Any(participant => participant.PlayerProfile?.UserId == caller.UserId));

    public static bool CanManage(Match match, MatchCaller caller) =>
        caller.IsAdmin || match.OrganizerId == caller.UserId;

    /// <summary>A match the caller cannot see is reported exactly like one that does not exist.</summary>
    internal static Match EnsureCanView(Match? match, MatchCaller caller) =>
        match != null && CanView(match, caller)
            ? match
            : throw new KeyNotFoundException("Partido no encontrado.");

    internal static Match EnsureCanManage(Match? match, MatchCaller caller) =>
        CanManage(EnsureCanView(match, caller), caller)
            ? match!
            : throw new UnauthorizedAccessException("Solo el organizador puede hacer esto.");
}
