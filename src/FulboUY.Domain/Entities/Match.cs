using FulboUY.Domain.Enums;

namespace FulboUY.Domain.Entities;

public class Match
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Location { get; set; }
    public DateTime Date { get; set; }
    public decimal FieldCost { get; set; }
    public int MaxPlayers { get; set; }
    public MatchStatus Status { get; set; } = MatchStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Null en los partidos anteriores a esta columna: solo los ve y administra un Admin
    public Guid? OrganizerId { get; set; }

    // Navegación
    public User? Organizer { get; set; }
    public ICollection<MatchParticipant> Participants { get; set; } = [];
    public ICollection<InviteLink> InviteLinks { get; set; } = [];
}
