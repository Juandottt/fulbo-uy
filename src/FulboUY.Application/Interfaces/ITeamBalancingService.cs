using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Permissions;

namespace FulboUY.Application.Interfaces;

public interface ITeamBalancingService
{
    Task<TeamsResultDto> BalanceTeamsAsync(Guid matchId, MatchCaller caller);

    /// <summary>Exchanges two players of different teams, so the size of each team never changes.</summary>
    Task<TeamsResultDto> SwapPlayersAsync(Guid matchId, Guid firstParticipantId, Guid secondParticipantId, MatchCaller caller);

    Task<TeamsResultDto> GetTeamsAsync(Guid matchId, MatchCaller caller);
}
