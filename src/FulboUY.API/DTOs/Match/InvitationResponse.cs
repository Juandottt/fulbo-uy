namespace FulboUY.API.DTOs.Match;

public class InvitationResponse
{
    public required string Location { get; set; }
    public DateTime Date { get; set; }
    public int MaxPlayers { get; set; }
    public int ParticipantCount { get; set; }
}
