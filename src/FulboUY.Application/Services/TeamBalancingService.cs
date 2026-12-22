using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Permissions;
using FulboUY.Domain.Enums;

namespace FulboUY.Application.Services;

public class TeamBalancingService : ITeamBalancingService
{
    private readonly IMatchRepository _matchRepository;
    private readonly IMatchParticipantRepository _participantRepository;

    public TeamBalancingService(IMatchRepository matchRepository, IMatchParticipantRepository participantRepository)
    {
        _matchRepository = matchRepository;
        _participantRepository = participantRepository;
    }

    // Locked so that nobody leaves the match between reading its players and saving their teams
    public Task<TeamsResultDto> BalanceTeamsAsync(Guid matchId, MatchCaller caller) =>
        _matchRepository.ExecuteLockedAsync(matchId, () => BalanceLockedAsync(matchId, caller));

    private async Task<TeamsResultDto> BalanceLockedAsync(Guid matchId, MatchCaller caller)
    {
        var match = MatchPermissions.EnsureCanManage(
            await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        // El partido debe estar completo para balancear equipos
        if (match.Status == MatchStatus.Open)
            throw new InvalidOperationException("El partido no tiene el cupo completo todavía.");

        if (match.Status == MatchStatus.Played)
            throw new InvalidOperationException("El partido ya fue jugado.");

        if (!match.Participants.Any())
            throw new InvalidOperationException("El partido no tiene participantes.");

        var withoutLevel = match.Participants.Where(p => p.Level == null).Select(p => p.DisplayName).ToList();
        if (withoutLevel.Count > 0)
            throw new InvalidOperationException($"Falta el nivel de: {string.Join(", ", withoutLevel)}.");

        AssignTeams(match.Participants);
        foreach (var participant in match.Participants)
        {
            participant.ProposedTeamNumber = participant.TeamNumber;
            await _participantRepository.UpdateAsync(participant);
        }

        return BuildTeamsResult(match.Participants.ToList());
    }

    /// <summary>
    /// Snake draft (1-2-2-1), then swaps between teams for as long as one reduces the difference between
    /// the sums of levels. The result is never worse than the draft, and swaps keep the size of each team.
    /// </summary>
    private static void AssignTeams(IEnumerable<Domain.Entities.MatchParticipant> participants)
    {
        // The id breaks ties, so the same players and levels always give the same teams.
        var ordered = participants.OrderByDescending(p => p.Level).ThenBy(p => p.Id).ToList();
        for (var i = 0; i < ordered.Count; i++)
            ordered[i].TeamNumber = i % 4 is 0 or 3 ? 1 : 2;

        while (true)
        {
            var team1 = ordered.Where(p => p.TeamNumber == 1).ToList();
            var team2 = ordered.Where(p => p.TeamNumber == 2).ToList();
            var difference = team1.Sum(p => p.Level) - team2.Sum(p => p.Level);

            var best = team1
                .SelectMany(_ => team2, (one, two) => new
                {
                    One = one,
                    Two = two,
                    Difference = Math.Abs((difference - 2 * (one.Level - two.Level)) ?? 0)
                })
                .MinBy(swap => swap.Difference);
            if (best == null || best.Difference >= Math.Abs(difference ?? 0)) return;

            best.One.TeamNumber = 2;
            best.Two.TeamNumber = 1;
        }
    }

    public Task<TeamsResultDto> SwapPlayersAsync(
        Guid matchId, Guid firstParticipantId, Guid secondParticipantId, MatchCaller caller) =>
        _matchRepository.ExecuteLockedAsync(matchId, async () =>
        {
            var match = MatchPermissions.EnsureCanManage(
                await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

            if (match.Status == MatchStatus.Played)
                throw new InvalidOperationException("El partido ya fue jugado.");

            var first = FindParticipant(match, firstParticipantId);
            var second = FindParticipant(match, secondParticipantId);

            if (first.TeamNumber == 0 || second.TeamNumber == 0)
                throw new InvalidOperationException("Primero hay que balancear los equipos.");
            if (first.TeamNumber == second.TeamNumber)
                throw new InvalidOperationException("Elegí un jugador de cada equipo.");

            (first.TeamNumber, second.TeamNumber) = (second.TeamNumber, first.TeamNumber);
            await _participantRepository.UpdateAsync(first);
            await _participantRepository.UpdateAsync(second);

            return BuildTeamsResult(match.Participants.ToList());
        });

    private static Domain.Entities.MatchParticipant FindParticipant(Domain.Entities.Match match, Guid participantId) =>
        match.Participants.FirstOrDefault(p => p.Id == participantId)
            ?? throw new KeyNotFoundException("Participante no encontrado.");

    public async Task<TeamsResultDto> GetTeamsAsync(Guid matchId, MatchCaller caller)
    {
        var match = MatchPermissions.EnsureCanView(
            await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        return BuildTeamsResult(match.Participants.ToList());
    }

    private static TeamsResultDto BuildTeamsResult(List<Domain.Entities.MatchParticipant> participants)
    {
        var team1 = participants.Where(p => p.TeamNumber == 1).ToList();
        var team2 = participants.Where(p => p.TeamNumber == 2).ToList();

        var avgTeam1 = team1.Average(p => p.Level) ?? 0;
        var avgTeam2 = team2.Average(p => p.Level) ?? 0;

        return new TeamsResultDto
        {
            Team1 = new TeamDto
            {
                TeamNumber = 1,
                Players = team1.Select(p => ParticipantMapper.ToDto(p)),
                AverageSkill = Math.Round(avgTeam1, 2),
                TotalSkill = team1.Sum(p => p.Level) ?? 0
            },
            Team2 = new TeamDto
            {
                TeamNumber = 2,
                Players = team2.Select(p => ParticipantMapper.ToDto(p)),
                AverageSkill = Math.Round(avgTeam2, 2),
                TotalSkill = team2.Sum(p => p.Level) ?? 0
            },
            SkillDifference = Math.Abs(team1.Sum(p => p.Level) - team2.Sum(p => p.Level) ?? 0),
            ModifiedByOrganizer = participants.Any(p => p.TeamNumber != p.ProposedTeamNumber)
        };
    }
}
