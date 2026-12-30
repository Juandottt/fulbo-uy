using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Permissions;
using FulboUY.Application.Privacy;
using FulboUY.Domain.Entities;
using FulboUY.Domain.Enums;

namespace FulboUY.Application.Services;

public class InvitationService : IInvitationService
{
    private const int MaxNameLength = 100;

    private readonly IInviteLinkRepository _linkRepository;
    private readonly IMatchRepository _matchRepository;
    private readonly IMatchParticipantRepository _participantRepository;
    private readonly IPlayerProfileRepository _profileRepository;

    public InvitationService(
        IInviteLinkRepository linkRepository,
        IMatchRepository matchRepository,
        IMatchParticipantRepository participantRepository,
        IPlayerProfileRepository profileRepository)
    {
        _linkRepository = linkRepository;
        _matchRepository = matchRepository;
        _participantRepository = participantRepository;
        _profileRepository = profileRepository;
    }

    public async Task<InviteLinkDto> GetOrCreateLinkAsync(Guid matchId, MatchCaller caller)
    {
        var match = MatchPermissions.EnsureCanManage(
            await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        if (match.Status != MatchStatus.Open || match.Date <= DateTime.UtcNow)
            throw new InvalidOperationException("El partido ya no recibe jugadores.");

        var link = await _linkRepository.GetActiveByMatchIdAsync(matchId)
            ?? await _linkRepository.CreateAsync(new InviteLink { MatchId = matchId, ExpiresAt = match.Date });

        return MapToDto(link);
    }

    public async Task<InviteLinkDto?> GetActiveLinkAsync(Guid matchId, MatchCaller caller)
    {
        MatchPermissions.EnsureCanManage(await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        var link = await _linkRepository.GetActiveByMatchIdAsync(matchId);
        return link == null ? null : MapToDto(link);
    }

    public async Task DeactivateLinkAsync(Guid matchId, MatchCaller caller)
    {
        MatchPermissions.EnsureCanManage(await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);
        await _linkRepository.RevokeAllAsync(matchId);
    }

    public async Task<InvitationDto> GetInvitationAsync(Guid token)
    {
        var match = await GetOpenMatchAsync(await GetInvitedMatchIdAsync(token));

        return new InvitationDto
        {
            Location = match.Location,
            Date = match.Date,
            MaxPlayers = match.MaxPlayers,
            ParticipantCount = match.Participants.Count
        };
    }

    public async Task<MatchParticipantDto> JoinAsGuestAsync(Guid token, string? name, string? privacyVersion)
    {
        var guestName = name?.Trim();
        if (string.IsNullOrEmpty(guestName))
            throw new ArgumentException("Escribí tu nombre.");
        if (guestName.Length > MaxNameLength)
            throw new ArgumentException($"El nombre no puede superar los {MaxNameLength} caracteres.");
        PrivacyNotice.EnsureAccepted(privacyVersion);

        var matchId = await GetInvitedMatchIdAsync(token);
        var participant = await _matchRepository.ExecuteLockedAsync(matchId, async () =>
        {
            var match = await GetOpenMatchAsync(matchId);

            // Sin cuenta, el nombre es lo único que distingue a un invitado de otro jugador
            if (match.Participants.Any(p => string.Equals(p.DisplayName, guestName, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Ya hay alguien anotado con ese nombre. Agregá tu apellido o apodo.");

            return await MatchSignUp.AddAsync(
                match,
                new MatchParticipant
                {
                    MatchId = matchId,
                    GuestName = guestName,
                    PrivacyVersion = privacyVersion,
                    PrivacyAcceptedAt = DateTime.UtcNow
                },
                _participantRepository,
                _matchRepository);
        });

        return ParticipantMapper.ToDto(participant);
    }

    public async Task<MatchParticipantDto> JoinAsPlayerAsync(Guid token, Guid userId)
    {
        var matchId = await GetInvitedMatchIdAsync(token);
        var participant = await _matchRepository.ExecuteLockedAsync(matchId, async () =>
            await MatchSignUp.AddPlayerAsync(
                await GetOpenMatchAsync(matchId), userId, _profileRepository, _participantRepository, _matchRepository));

        return ParticipantMapper.ToDto(participant);
    }

    private async Task<Guid> GetInvitedMatchIdAsync(Guid token)
    {
        var link = await _linkRepository.GetByTokenAsync(token);

        // Un link inexistente, desactivado o vencido se informa igual
        return link is { IsRevoked: false } && link.ExpiresAt > DateTime.UtcNow
            ? link.MatchId
            : throw new KeyNotFoundException("El link no es válido o ya no está activo.");
    }

    private async Task<Match> GetOpenMatchAsync(Guid matchId)
    {
        var match = await _matchRepository.GetByIdWithParticipantsAsync(matchId)
            ?? throw new KeyNotFoundException("Partido no encontrado.");

        return match.Status == MatchStatus.Open
            ? match
            : throw new InvalidOperationException("El partido ya está completo.");
    }

    private static InviteLinkDto MapToDto(InviteLink link) => new() { Token = link.Token, ExpiresAt = link.ExpiresAt };
}
