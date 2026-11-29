using Usuarios.Application.DTOs.Usuarios;

public class LoginResponseDTO : AuthTokensDTO
{
    public UsuarioDTO Usuario { get; set; } = null!;
}