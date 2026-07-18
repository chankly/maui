namespace HSoft.Boardgame.Api.Application.Services
{
    public interface IJwtTokenService
    {
        string GenerateToken(Guid userId, string email);
        RefreshTokenGenerationResult GenerateRefreshToken();
    }
}
