using FulboUY.Domain.Enums;

namespace FulboUY.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public UserRole Role { get; set; } = UserRole.Player;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Prueba de la aceptación del aviso de privacidad. Null = cuenta anterior al aviso
    public string? PrivacyVersion { get; set; }
    public DateTime? PrivacyAcceptedAt { get; set; }

    // Navegación
    public PlayerProfile? Profile { get; set; }
}
