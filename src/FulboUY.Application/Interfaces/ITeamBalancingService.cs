using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Permissions;

namespace FulboUY.Application.Interfaces;

public interface ITeamBalancingService
{
    Task<TeamsResultDto> BalanceTeamsAsync(Guid matchId, MatchCaller caller);
    Task<TeamsResultDto> GetTeamsAsync(Guid matchId, MatchCaller caller);
}
