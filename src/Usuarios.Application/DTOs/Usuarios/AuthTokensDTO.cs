public class AuthTokensDTO
{
    public string AccessToken { get; set; } = null!;
    public DateTimeOffset ExpiresAt { get; set; }

    public string RefreshToken { get; set; } = null!;
    public DateTimeOffset RefreshTokenExpiresAt { get; set; }
}