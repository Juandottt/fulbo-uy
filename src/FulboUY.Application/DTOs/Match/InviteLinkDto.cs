namespace FulboUY.Application.DTOs.Match;

public class InviteLinkDto
{
    public Guid Token { get; set; }
    public DateTime ExpiresAt { get; set; }
}
