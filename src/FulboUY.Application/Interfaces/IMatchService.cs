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
}
