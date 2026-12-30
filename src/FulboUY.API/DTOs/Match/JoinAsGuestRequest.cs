namespace FulboUY.API.DTOs.Match;

public class JoinAsGuestRequest
{
    public string? Name { get; set; }

    /// <summary>Version of the privacy notice that the person accepted.</summary>
    public string? PrivacyVersion { get; set; }
}
