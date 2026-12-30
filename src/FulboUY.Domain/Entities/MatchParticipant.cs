namespace FulboUY.Domain.Entities;

public class MatchParticipant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MatchId { get; set; }

    // Un participante es un jugador con perfil o un invitado que solo dejó su nombre
    public Guid? PlayerProfileId { get; set; }
    public string? GuestName { get; set; }

    // Nivel (1-10) que pone el organizador, incluye el estado físico. Null = todavía no lo puso
    public int? Level { get; set; }

    public int TeamNumber { get; set; } = 0; // 0 = sin asignar, 1 o 2 = equipo

    // Equipo que propuso la app; si difiere de TeamNumber, el organizador lo cambió
    public int ProposedTeamNumber { get; set; } = 0;

    public bool HasPaid { get; set; } = false;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    // Prueba de la aceptación del aviso de privacidad; solo para invitados, la cuenta guarda la suya
    public string? PrivacyVersion { get; set; }
    public DateTime? PrivacyAcceptedAt { get; set; }

    // Navegación
    public Match Match { get; set; } = null!;
    public PlayerProfile? PlayerProfile { get; set; }

    public string DisplayName => GuestName ?? PlayerProfile?.Name ?? "Desconocido";
}
