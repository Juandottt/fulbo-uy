using FulboUY.Application.DTOs.Match;
using FulboUY.Domain.Entities;

namespace FulboUY.Application.Services;

internal static class ParticipantMapper
{
    /// <summary>The level is the organizer's private opinion, so it is left out unless asked for.</summary>
    public static MatchParticipantDto ToDto(MatchParticipant participant, bool includeLevel = false) => new()
    {
        Id = participant.Id,
        MatchId = participant.MatchId,
        UserId = participant.PlayerProfile?.UserId,
        PlayerProfileId = participant.PlayerProfileId,
        PlayerName = participant.DisplayName,
        TeamNumber = participant.TeamNumber,
        Level = includeLevel ? participant.Level : null,
        HasPaid = participant.HasPaid,
        JoinedAt = participant.JoinedAt
    };
}
