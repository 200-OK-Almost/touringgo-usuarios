using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Usuarios.Application.DTOs.Usuarios;
using Usuarios.Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;

namespace Usuarios.Application.Services
{
    public class AuthService: IAuthService
    {
        private readonly IUsuarioService _usuarioService;
        private readonly ITokenService _tokenService;
        private readonly IRefreshTokenService _refreshTokenService;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IConfiguration _configuration;

        public AuthService(
            IUsuarioService usuarioService, 
            ITokenService tokenService, 
            IRefreshTokenService refreshTokenService, 
            IRefreshTokenRepository refreshTokenRepository, 
            IConfiguration configuration)
        {
            _usuarioService = usuarioService;
            _tokenService = tokenService;
            _refreshTokenService = refreshTokenService;
            _refreshTokenRepository = refreshTokenRepository;
            _configuration = configuration;
        }
        public async Task<LoginResponseDTO> LoginWithGoogleAsync(
            GoogleUsuarioInfoDTO googleInfo)
        {
            var usuario = await _usuarioService
                .GetOrCreateUsuarioGoogleAsync(googleInfo);

            var accessToken = _tokenService.GenerateToken(usuario);

            var now = DateTime.UtcNow;

            var familyId = Guid.NewGuid();

            var refreshToken = _refreshTokenService.GenerateToken();

            var expirationDays = int.Parse(
                _configuration["Jwt:RefreshTokenExpirationDays"] ?? "7"
            );
            var refreshExpiresAt = DateTime.UtcNow.AddDays(expirationDays);

            var refreshTokenEntity = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UsuarioId = usuario.Id,
                FamilyId = familyId,
                TokenHash = _refreshTokenService.HashToken(refreshToken),
                CreatedAt = now,
                ExpiresAt = refreshExpiresAt
            };

            await _refreshTokenRepository.ExecuteInTransactionAsync(async () =>
            {
                await _refreshTokenRepository.AddAsync(refreshTokenEntity);
                return true;
            });

            return new LoginResponseDTO
            {
                AccessToken = accessToken.AccessToken,
                ExpiresAt = accessToken.ExpiresAt,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshExpiresAt,
                Usuario = usuario
            };
        }

        public async Task<AuthTokensDTO?> RefreshAsync(string refreshToken)
        {
            return await _refreshTokenRepository.ExecuteInTransactionAsync(
                async () =>
                {
                    var now = DateTime.UtcNow;

                    var hash = _refreshTokenService.HashToken(refreshToken);

                    var storedToken = await _refreshTokenRepository
                        .GetByHashForUpdateAsync(hash);

                    if (storedToken is null)
                        return null;

                    // Un token ya utilizado fue presentado nuevamente.
                    // Revocamos toda la familia por posible reutilización.
                    if (storedToken.RevokedAt.HasValue)
                    {
                        await _refreshTokenRepository.RevokeFamilyAsync(
                            storedToken.FamilyId,
                            now
                        );

                        return null;
                    }

                    if (storedToken.ExpiresAt <= now)
                        return null;

                    var usuario = await _usuarioService.GetUsuarioById(
                        storedToken.UsuarioId
                    );

                    if (usuario is null)
                    {
                        await _refreshTokenRepository.RevokeFamilyAsync(
                            storedToken.FamilyId,
                            now
                        );

                        return null;
                    }

                    // Generamos el siguiente Refresh Token.
                    var newRefreshToken = _refreshTokenService.GenerateToken();

                    var newRefreshTokenHash =
                        _refreshTokenService.HashToken(newRefreshToken);

                    var expirationDays = int.Parse(
                        _configuration["Jwt:RefreshTokenExpirationDays"] ?? "7"
                    );
                    var refreshExpiresAt = DateTime.UtcNow.AddDays(expirationDays);

                    // Invalidamos el anterior.
                    storedToken.RevokedAt = now;
                    storedToken.ReplacedByTokenHash = newRefreshTokenHash;

                    // Persistimos el nuevo manteniendo la familia.
                    await _refreshTokenRepository.AddAsync(new RefreshToken
                    {
                        Id = Guid.NewGuid(),
                        UsuarioId = storedToken.UsuarioId,
                        FamilyId = storedToken.FamilyId,
                        TokenHash = newRefreshTokenHash,
                        CreatedAt = now,
                        ExpiresAt = refreshExpiresAt
                    });

                    // Generamos un nuevo Access Token.
                    var accessToken = _tokenService.GenerateToken(usuario);

                    return new AuthTokensDTO
                    {
                        AccessToken = accessToken.AccessToken,
                        ExpiresAt = accessToken.ExpiresAt,
                        RefreshToken = newRefreshToken,
                        RefreshTokenExpiresAt = refreshExpiresAt
                    };
                }
            );
        }
        public async Task RevokeRefreshTokenAsync(string? refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return;

            var hash = _refreshTokenService.HashToken(refreshToken);

            await _refreshTokenRepository.ExecuteInTransactionAsync(async () =>
            {
                var storedToken = await _refreshTokenRepository
                    .GetByHashForUpdateAsync(hash);

                if (storedToken is not null && !storedToken.RevokedAt.HasValue)
                {
                    await _refreshTokenRepository.RevokeFamilyAsync(
                        storedToken.FamilyId,
                        DateTime.UtcNow
                    );
                }

                return true;
            });
        }
    }
}
