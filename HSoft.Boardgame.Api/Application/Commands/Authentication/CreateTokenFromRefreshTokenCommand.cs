using CSharpFunctionalExtensions;
using HSoft.Boardgame.Models.User.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.Authentication
{
    public class CreateTokenFromRefreshTokenCommand : IRequest<Result<AuthenticatedResponse>>
    {
        public CreateTokenFromRefreshTokenCommand(string refreshToken)
        {
            RefreshToken = refreshToken;
        }

        public string RefreshToken { get; set; }
    }
}
