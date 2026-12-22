using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Permissions;

namespace FulboUY.Application.Interfaces;

public interface IMatchService
{
    Task<MatchDto> CreateAsync(Guid organizerId, string location, DateTime date, decimal fieldCost, int maxPlayers);
    Task<MatchDto?> GetByIdAsync(Guid id, MatchCaller caller);
    Task<IEnumerable<MatchDto>> GetAllAsync(MatchCaller caller);
    Task<MatchParticipantDto> JoinMatchAsync(Guid matchId, MatchCaller caller);
    Task<IEnumerable<MatchParticipantDto>> GetParticipantsAsync(Guid matchId, MatchCaller caller);
    Task<MatchParticipantDto> SetParticipantLevelAsync(Guid matchId, Guid participantId, int level, MatchCaller caller);

    /// <summary>Frees the spot of someone who will not play, and clears the teams because they no longer match the players.</summary>
    Task RemoveParticipantAsync(Guid matchId, Guid participantId, MatchCaller caller);
}
