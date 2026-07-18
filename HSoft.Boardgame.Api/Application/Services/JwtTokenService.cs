using HSoft.Boardgame.Api.Application.Configuration;
using HSoft.Boardgame.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace HSoft.Boardgame.Api.Application.Services
{
    public sealed class JwtTokenService : IJwtTokenService
    {
        private readonly JwtOptions _jwtOptions;
        private readonly RefreshTokenOptions _refreshTokenOptions;

        public JwtTokenService(IOptions<ApplicationOptions> applicationOptions)
        {
            _jwtOptions = applicationOptions.Value.JwtOptions!;
            _refreshTokenOptions = applicationOptions.Value.RefreshTokenOptions!;
        }

        public string GenerateToken(Guid userId, string email)
        {
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new(JwtRegisteredClaimNames.Email, email),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var expires = DateTime.UtcNow.AddMinutes(_jwtOptions.ExpirationMinutes);

            var token = new JwtSecurityToken(
                issuer: _jwtOptions.Issuer,
                audience: _jwtOptions.Audience,
                claims: claims,
                expires: expires,
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public RefreshTokenGenerationResult GenerateRefreshToken()
        {
            var randomBytes = RandomNumberGenerator.GetBytes(_refreshTokenOptions.TokenSizeInBytes);
            var token = Convert.ToBase64String(randomBytes);

            var createdAtUtc = DateTime.UtcNow;
            var expiresAtUtc = createdAtUtc.AddDays(_refreshTokenOptions.ExpirationDays);

            return new RefreshTokenGenerationResult
            {
                Token = token,
                CreatedAtUtc = createdAtUtc,
                ExpiresAtUtc = expiresAtUtc
            };
        }
    }

    public sealed class RefreshTokenGenerationResult
    {
        public string Token { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; }

        public DateTime ExpiresAtUtc { get; set; }
    }
}
