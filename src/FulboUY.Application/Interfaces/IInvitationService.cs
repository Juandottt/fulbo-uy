using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Permissions;

namespace FulboUY.Application.Interfaces;

public interface IInvitationService
{
    Task<InviteLinkDto> GetOrCreateLinkAsync(Guid matchId, MatchCaller caller);
    Task<InviteLinkDto?> GetActiveLinkAsync(Guid matchId, MatchCaller caller);
    Task DeactivateLinkAsync(Guid matchId, MatchCaller caller);
    Task<InvitationDto> GetInvitationAsync(Guid token);
    Task<MatchParticipantDto> JoinAsGuestAsync(Guid token, string? name, string? privacyVersion);
    Task<MatchParticipantDto> JoinAsPlayerAsync(Guid token, Guid userId);
}
