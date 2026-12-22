namespace FulboUY.Application.DTOs.Match;

/// <summary>What anyone holding the link can see: enough to decide whether to sign up, and no names.</summary>
public class InvitationDto
{
    public required string Location { get; set; }
    public DateTime Date { get; set; }
    public int MaxPlayers { get; set; }
    public int ParticipantCount { get; set; }
}
