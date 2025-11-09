using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly JwtSettings _jwtSettings;
        private readonly SymmetricSecurityKey _securityKey;
        private readonly SigningCredentials _signingCredentials;

        public AuthService(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            
            var jwtSection = configuration.GetSection("JwtSettings");
            _jwtSettings = new JwtSettings
            {
                SecretKey = jwtSection["SecretKey"] ?? "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLong!",
                Issuer = jwtSection["Issuer"] ?? "Backend",
                Audience = jwtSection["Audience"] ?? "BackendUsers",
                AccessTokenExpiresInMinutes = int.TryParse(jwtSection["AccessTokenExpiresInMinutes"], out var accessMinutes) ? accessMinutes : 15,
                RefreshTokenExpiresInDays = int.TryParse(jwtSection["RefreshTokenExpiresInDays"], out var refreshDays) ? refreshDays : 7
            };

            _securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
            _signingCredentials = new SigningCredentials(_securityKey, SecurityAlgorithms.HmacSha256);
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto loginDto)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == loginDto.Email.ToLowerInvariant());

            if (user == null || !VerifyPassword(loginDto.Password, user.PasswordHash))
                return null;

            var refreshToken = GenerateRefreshToken();
            var refreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiresInDays);

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiry = refreshTokenExpiry;
            await _context.SaveChangesAsync();

            return CreateAuthResponse(user, refreshToken, refreshTokenExpiry);
        }

        public async Task<AuthResponseDto?> RegisterAsync(RegisterDto registerDto)
        {
            var emailLower = registerDto.Email.ToLowerInvariant();
            
            // Check if user already exists
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == emailLower);

            if (existingUser != null)
                return null;

            var refreshToken = GenerateRefreshToken();
            var refreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiresInDays);

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                Name = registerDto.Name.Trim(),
                Email = emailLower,
                PasswordHash = HashPassword(registerDto.Password),
                RefreshToken = refreshToken,
                RefreshTokenExpiry = refreshTokenExpiry,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreateAuthResponse(user, refreshToken, refreshTokenExpiry);
        }

        public async Task<AuthResponseDto?> RefreshTokenAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return null;

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.RefreshToken == refreshToken);

            if (user == null || user.RefreshTokenExpiry == null || user.RefreshTokenExpiry <= DateTime.UtcNow)
                return null;

            // Generate new access token and refresh token (token rotation)
            var newRefreshToken = GenerateRefreshToken();
            var newRefreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiresInDays);

            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiry = newRefreshTokenExpiry;
            await _context.SaveChangesAsync();

            return CreateAuthResponse(user, newRefreshToken, newRefreshTokenExpiry);
        }

        public async Task<AuthResponseDto?> RegenerateTokensAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return null;

            // Always regenerate both tokens (token rotation for security)
            var newRefreshToken = GenerateRefreshToken();
            var newRefreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiresInDays);

            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiry = newRefreshTokenExpiry;
            await _context.SaveChangesAsync();

            return CreateAuthResponse(user, newRefreshToken, newRefreshTokenExpiry);
        }

        public async Task<AuthResponseDto?> GenerateNewTokenForUserAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return null;

            // If user doesn't have a refresh token or it's expired, generate a new one
            if (string.IsNullOrEmpty(user.RefreshToken) || 
                user.RefreshTokenExpiry == null || 
                user.RefreshTokenExpiry <= DateTime.UtcNow)
            {
                user.RefreshToken = GenerateRefreshToken();
                user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiresInDays);
                await _context.SaveChangesAsync();
            }

            return CreateAuthResponse(user, user.RefreshToken, user.RefreshTokenExpiry.Value);
        }

        public async Task<bool> RevokeTokenAsync(string userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return false;

            user.RefreshToken = null;
            user.RefreshTokenExpiry = null;
            await _context.SaveChangesAsync();

            return true;
        }

        public string GenerateToken(string userId, string email)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Email, email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpiresInMinutes),
                signingCredentials: _signingCredentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string GenerateRefreshToken()
        {
            var randomNumber = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        private AuthResponseDto CreateAuthResponse(User user, string refreshToken, DateTime refreshTokenExpiry)
        {
            var token = GenerateToken(user.Id, user.Email);
            var tokenExpiry = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpiresInMinutes);

            return new AuthResponseDto
            {
                Token = token,
                RefreshToken = refreshToken,
                TokenExpiry = tokenExpiry,
                RefreshTokenExpiry = refreshTokenExpiry,
                UserId = user.Id,
                Email = user.Email,
                Name = user.Name
            };
        }

        private string HashPassword(string password)
        {
            // Use SHA256 with salt for better security
            // In production, consider using BCrypt or Argon2
            using var sha256 = SHA256.Create();
            var salt = Encoding.UTF8.GetBytes("BackendSalt2024"); // In production, use a unique salt per user
            var passwordBytes = Encoding.UTF8.GetBytes(password);
            var saltedPassword = new byte[salt.Length + passwordBytes.Length];
            
            Buffer.BlockCopy(salt, 0, saltedPassword, 0, salt.Length);
            Buffer.BlockCopy(passwordBytes, 0, saltedPassword, salt.Length, passwordBytes.Length);
            
            var hashedBytes = sha256.ComputeHash(saltedPassword);
            return Convert.ToBase64String(hashedBytes);
        }

        private bool VerifyPassword(string password, string passwordHash)
        {
            var hashOfInput = HashPassword(password);
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromBase64String(hashOfInput),
                Convert.FromBase64String(passwordHash)
            );
        }
    }
}

