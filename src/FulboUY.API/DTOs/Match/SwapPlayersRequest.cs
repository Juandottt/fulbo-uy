namespace FulboUY.API.DTOs.Match;

public class SwapPlayersRequest
{
    public Guid FirstParticipantId { get; set; }
    public Guid SecondParticipantId { get; set; }
}
