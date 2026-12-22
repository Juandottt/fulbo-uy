using FulboUY.Application.DTOs.Match;
using FulboUY.Application.Permissions;

namespace FulboUY.Application.Interfaces;

public interface ICostSplitService
{
    Task<CostSplitDto> GetCostSplitAsync(Guid matchId, MatchCaller caller);
    Task<MatchParticipantDto> ConfirmPaymentAsync(Guid matchId, Guid participantId, MatchCaller caller);
    Task<MatchParticipantDto> UndoPaymentAsync(Guid matchId, Guid participantId, MatchCaller caller);
    Task<IEnumerable<PaymentStatusDto>> GetPaymentStatusAsync(Guid matchId, MatchCaller caller);
}
