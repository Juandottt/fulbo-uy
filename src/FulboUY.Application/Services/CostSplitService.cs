using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Interfaces;
using FulboUY.Application.Permissions;

namespace FulboUY.Application.Services;

public class CostSplitService : ICostSplitService
{
    private readonly IMatchRepository _matchRepository;
    private readonly IMatchParticipantRepository _participantRepository;

    public CostSplitService(IMatchRepository matchRepository, IMatchParticipantRepository participantRepository)
    {
        _matchRepository = matchRepository;
        _participantRepository = participantRepository;
    }

    public async Task<CostSplitDto> GetCostSplitAsync(Guid matchId, MatchCaller caller)
    {
        var match = MatchPermissions.EnsureCanView(
            await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        var participants = match.Participants.ToList();
        var playerCount = participants.Count;

        if (playerCount == 0)
            throw new InvalidOperationException("El partido no tiene participantes.");

        var costPerPlayer = Math.Round(match.FieldCost / playerCount, 2);
        var paidCount = participants.Count(p => p.HasPaid);

        return new CostSplitDto
        {
            MatchId = matchId,
            TotalCost = match.FieldCost,
            PlayerCount = playerCount,
            CostPerPlayer = costPerPlayer,
            PaidCount = paidCount,
            PendingCount = playerCount - paidCount
        };
    }

    public Task<MatchParticipantDto> ConfirmPaymentAsync(Guid matchId, Guid participantId, MatchCaller caller) =>
        SetPaymentAsync(matchId, participantId, caller, hasPaid: true);

    public Task<MatchParticipantDto> UndoPaymentAsync(Guid matchId, Guid participantId, MatchCaller caller) =>
        SetPaymentAsync(matchId, participantId, caller, hasPaid: false);

    private async Task<MatchParticipantDto> SetPaymentAsync(
        Guid matchId, Guid participantId, MatchCaller caller, bool hasPaid)
    {
        // Verificar que el partido existe y que el usuario puede administrarlo
        MatchPermissions.EnsureCanManage(await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        // Verificar que el participante existe y pertenece a este partido
        var participant = await _participantRepository.GetByIdAsync(participantId)
            ?? throw new KeyNotFoundException("Participante no encontrado.");

        if (participant.MatchId != matchId)
            throw new ArgumentException("El participante no pertenece a este partido.");

        if (participant.HasPaid == hasPaid)
            throw new InvalidOperationException(
                hasPaid ? "El jugador ya confirmó su pago." : "El jugador todavía no tiene un pago confirmado.");

        participant.HasPaid = hasPaid;
        var updated = await _participantRepository.UpdateAsync(participant);

        return ParticipantMapper.ToDto(updated);
    }

    public async Task<IEnumerable<PaymentStatusDto>> GetPaymentStatusAsync(Guid matchId, MatchCaller caller)
    {
        MatchPermissions.EnsureCanView(await _matchRepository.GetByIdWithParticipantsAsync(matchId), caller);

        var participants = await _participantRepository.GetByMatchIdAsync(matchId);

        return participants.Select(p => new PaymentStatusDto
        {
            ParticipantId = p.Id,
            PlayerProfileId = p.PlayerProfileId,
            PlayerName = p.DisplayName,
            HasPaid = p.HasPaid
        });
    }
}
