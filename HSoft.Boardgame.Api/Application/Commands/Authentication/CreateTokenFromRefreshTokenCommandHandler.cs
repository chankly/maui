using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Application.Configuration;
using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Api.Application.Services;
using HSoft.Boardgame.Api.Domain.Entities;
using HSoft.Boardgame.Models.User.Response;
using Mediator;
using Microsoft.Extensions.Options;

namespace HSoft.Boardgame.Api.Application.Commands.Authentication
{
    public class CreateTokenFromRefreshTokenCommandHandler(IRefreshTokenRepository RefreshTokenRepository, 
                                                           IJwtTokenService JwtTokenService,
                                                           IOptions<ApplicationOptions> applicationOptions) 
        : IRequestHandler<CreateTokenFromRefreshTokenCommand, Result<AuthenticatedResponse>>
    {
        public async ValueTask<Result<AuthenticatedResponse>> Handle(CreateTokenFromRefreshTokenCommand request, CancellationToken cancellationToken)
        {
            var existingRefreshToken = await RefreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);

            var user = existingRefreshToken!.User;

            var newAccessToken = JwtTokenService.GenerateToken(user.Id, user.Email);

            var generatedRefreshToken = JwtTokenService.GenerateRefreshToken();

            var newRefreshToken = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Token = generatedRefreshToken.Token,
                CreatedAtUtc = generatedRefreshToken.CreatedAtUtc,
                ExpiresAtUtc = generatedRefreshToken.ExpiresAtUtc
            };

            existingRefreshToken.RevokedAtUtc = DateTime.UtcNow;
            existingRefreshToken.ReplacedByToken = newRefreshToken.Token;

            await RefreshTokenRepository.AddAsync(newRefreshToken);

            var userResponse = new UserResponse(user.Id, user.Email, user.DisplayName, false);
            return Result.Success(new AuthenticatedResponse(newAccessToken, newRefreshToken.Token, (int)TimeSpan.FromMinutes(applicationOptions.Value.JwtOptions.ExpirationMinutes).TotalSeconds, userResponse));
        }
    }
}
