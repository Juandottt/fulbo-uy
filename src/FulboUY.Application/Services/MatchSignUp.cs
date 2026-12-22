using FulboUY.Application.Interfaces;
using FulboUY.Domain.Entities;
using FulboUY.Domain.Enums;

namespace FulboUY.Application.Services;

/// <summary>
/// The sign-up steps shared by every way of joining. Call them inside
/// <see cref="IMatchRepository.ExecuteLockedAsync{T}"/>, with the match loaded there, so that two
/// people cannot take the same last spot.
/// </summary>
internal static class MatchSignUp
{
    public static async Task<MatchParticipant> AddPlayerAsync(
        Match match,
        Guid userId,
        IPlayerProfileRepository profileRepository,
        IMatchParticipantRepository participantRepository,
        IMatchRepository matchRepository)
    {
        var profile = await profileRepository.GetByUserIdAsync(userId)
            ?? throw new InvalidOperationException("El usuario no tiene un perfil de jugador. Crea tu perfil primero.");

        if (await participantRepository.ExistsAsync(match.Id, profile.Id))
            throw new InvalidOperationException("Ya estás inscripto en este partido.");

        return await AddAsync(
            match,
            new MatchParticipant { MatchId = match.Id, PlayerProfileId = profile.Id, PlayerProfile = profile },
            participantRepository,
            matchRepository);
    }

    public static async Task<MatchParticipant> AddAsync(
        Match match,
        MatchParticipant participant,
        IMatchParticipantRepository participantRepository,
        IMatchRepository matchRepository)
    {
        var created = await participantRepository.CreateAsync(participant);

        if (await participantRepository.CountByMatchIdAsync(match.Id) >= match.MaxPlayers)
        {
            match.Status = MatchStatus.Full;
            await matchRepository.UpdateAsync(match);
        }

        return created;
    }
}
