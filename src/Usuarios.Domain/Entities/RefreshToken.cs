using Usuarios.Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; set; }

    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    // Identificador compartido por los tokens de una misma sesión.
    public Guid FamilyId { get; set; }

    // SHA-256 del token original, para no guardar el token en texto plano.
    public string TokenHash { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    // Permite relacionar un token con el que lo reemplazó.
    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive =>
        RevokedAt == null && ExpiresAt > DateTime.UtcNow;
}