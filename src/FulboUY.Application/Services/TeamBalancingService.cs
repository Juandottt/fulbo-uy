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

    public async Task<TeamsResultDto> BalanceTeamsAsync(Guid matchId, MatchCaller caller)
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

        var withoutLevel = match.Participants.Where(p => SkillOf(p) == null).Select(p => p.DisplayName).ToList();
        if (withoutLevel.Count > 0)
            throw new InvalidOperationException($"Falta el nivel de: {string.Join(", ", withoutLevel)}.");

        // Algoritmo greedy: ordenar por nivel (desc), asignar alternando
        var participantsWithSkill = match.Participants
            .Select(p => new { Participant = p, Skill = SkillOf(p) })
            .OrderByDescending(x => x.Skill)
            .ToList();

        // Asignar alternando: jugador 1 → equipo 1, jugador 2 → equipo 2, jugador 3 → equipo 1, etc.
        for (int i = 0; i < participantsWithSkill.Count; i++)
        {
            participantsWithSkill[i].Participant.TeamNumber = (i % 2 == 0) ? 1 : 2;
            await _participantRepository.UpdateAsync(participantsWithSkill[i].Participant);
        }

        return BuildTeamsResult(participantsWithSkill
            .Select(x => x.Participant)
            .ToList());
    }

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

        var avgTeam1 = team1.Average(SkillOf) ?? 0;
        var avgTeam2 = team2.Average(SkillOf) ?? 0;

        return new TeamsResultDto
        {
            Team1 = new TeamDto
            {
                TeamNumber = 1,
                Players = team1.Select(p => ParticipantMapper.ToDto(p)),
                AverageSkill = Math.Round(avgTeam1, 2)
            },
            Team2 = new TeamDto
            {
                TeamNumber = 2,
                Players = team2.Select(p => ParticipantMapper.ToDto(p)),
                AverageSkill = Math.Round(avgTeam2, 2)
            },
            SkillDifference = Math.Round(Math.Abs(avgTeam1 - avgTeam2), 2)
        };
    }

    /// <summary>The level set by the organizer or, without one, the average of the player's profile.</summary>
    private static double? SkillOf(Domain.Entities.MatchParticipant participant) =>
        (double?)participant.Level ??
        (participant.PlayerProfile is { } profile
            ? (profile.Speed + profile.Defense + profile.Passing + profile.Shooting) / 4.0
            : null);
}
