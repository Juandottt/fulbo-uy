namespace FulboUY.Application.DTOs.Match;

public class TeamsResultDto
{
    public TeamDto Team1 { get; set; } = new();
    public TeamDto Team2 { get; set; } = new();
    public double SkillDifference { get; set; }

    /// <summary>Whether the current teams differ from the ones the app proposed.</summary>
    public bool ModifiedByOrganizer { get; set; }
}
