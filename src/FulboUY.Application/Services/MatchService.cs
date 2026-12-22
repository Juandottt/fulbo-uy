using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Permissions;
using FulboUY.Domain.Entities;
using FulboUY.Domain.Enums;

namespace FulboUY.Application.Services;

public class MatchService : IMatchService
{
    private readonly IMatchRepository _matchRepository;
    private readonly IMatchParticipantRepository _participantRepository;
    private readonly IPlayerProfileRepository _profileRepository;

    public MatchService(
        IMatchRepository matchRepository,
        IMatchParticipantRepository participantRepository,
        IPlayerProfileRepository profileRepository)
    {
        _matchRepository = matchRepository;
        _participantRepository = participantRepository;
        _profileRepository = profileRepository;
    }

    public async Task<MatchDto> CreateAsync(Guid organizerId, string location, DateTime date, decimal fieldCost, int maxPlayers)
    {
        // Validar que la fecha sea futura
        if (date <= DateTime.UtcNow)
            throw new ArgumentException("La fecha del partido debe ser en el futuro.");

        // Validar que el precio sea positivo
        if (fieldCost <= 0)
            throw new ArgumentException("El precio de la cancha debe ser mayor a cero.");

        var match = new Match
        {
            Location = location,
            Date = date,
            FieldCost = fieldCost,
            MaxPlayers = maxPlayers,
            Status = MatchStatus.Open,
            OrganizerId = organizerId
        };

        var created = await _matchRepository.CreateAsync(match);
        return MapToDto(created);
    }

    public async Task<MatchDto?> GetByIdAsync(Guid id, MatchCaller caller)
    {
        var match = await _matchRepository.GetByIdWithParticipantsAsync(id);
        return match != null && MatchPermissions.CanView(match, caller) ? MapToDto(match) : null;
    }

    public async Task<IEnumerable<MatchDto>> GetAllAsync(MatchCaller caller)
    {
        var matches = await _matchRepository.GetAllAsync();
        return matches.Where(match => MatchPermissions.CanView(match, caller)).Select(MapToDto);
    }

    public async Task<MatchParticipantDto> JoinMatchAsync(Guid matchId, MatchCaller caller)
    {
        var participant = await _matchRepository.ExecuteLockedAsync(matchId, async () =>
        {
            var match = MatchPermissions.EnsureCanView(
                await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

            // El partido debe estar abierto
            if (match.Status != MatchStatus.Open)
                throw new InvalidOperationException("El partido no está disponible para inscripciones.");

            return await MatchSignUp.AddPlayerAsync(
                match, caller.UserId, _profileRepository, _participantRepository, _matchRepository);
        });

        return ParticipantMapper.ToDto(participant);
    }

    public async Task<IEnumerable<MatchParticipantDto>> GetParticipantsAsync(Guid matchId, MatchCaller caller)
    {
        // Verificar que el partido existe y que el usuario puede verlo
        var match = MatchPermissions.EnsureCanView(
            await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        var participants = await _participantRepository.GetByMatchIdAsync(matchId);
        var canManage = MatchPermissions.CanManage(match, caller);

        return participants.Select(participant => ParticipantMapper.ToDto(participant, includeLevel: canManage));
    }

    public async Task<MatchParticipantDto> SetParticipantLevelAsync(Guid matchId, Guid participantId, int level, MatchCaller caller)
    {
        var match = MatchPermissions.EnsureCanManage(
            await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        if (level is < 1 or > 10)
            throw new ArgumentException("El nivel debe estar entre 1 y 10.");

        var participant = match.Participants.FirstOrDefault(p => p.Id == participantId)
            ?? throw new KeyNotFoundException("Participante no encontrado.");

        participant.Level = level;
        return ParticipantMapper.ToDto(await _participantRepository.UpdateAsync(participant), includeLevel: true);
    }

    internal static MatchDto MapToDto(Match match) => new()
    {
        Id = match.Id,
        Location = match.Location,
        Date = match.Date,
        FieldCost = match.FieldCost,
        MaxPlayers = match.MaxPlayers,
        Status = match.Status.ToString(),
        ParticipantCount = match.Participants?.Count ?? 0,
        OrganizerId = match.OrganizerId,
        CreatedAt = match.CreatedAt
    };
}
