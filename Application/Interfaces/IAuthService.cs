using Application.DTOs;

namespace Application.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponseDto?> LoginAsync(LoginDto loginDto);
        Task<AuthResponseDto?> RegisterAsync(RegisterDto registerDto);
        Task<AuthResponseDto?> RefreshTokenAsync(string refreshToken);
        Task<AuthResponseDto?> RegenerateTokensAsync(string userId);
        Task<AuthResponseDto?> GenerateNewTokenForUserAsync(string userId);
        Task<bool> RevokeTokenAsync(string userId);
        string GenerateToken(string userId, string email);
        string GenerateRefreshToken();
    }
}

