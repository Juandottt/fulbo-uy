namespace FulboUY.API.DTOs.Match;

public class InviteLinkResponse
{
    public Guid Token { get; set; }
    public DateTime ExpiresAt { get; set; }
}
