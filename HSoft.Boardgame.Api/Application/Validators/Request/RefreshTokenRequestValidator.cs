using FluentValidation;
using HSoft.Boardgame.Models.RefreshToken.Request;

namespace HSoft.Boardgame.Api.Application.Validators.Request
{
    public class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
    {
        public RefreshTokenRequestValidator()
        {
            RuleFor(x => x.RefreshToken)
                .NotEmpty()
                .WithMessage("The refresh token is mandatory.");
        }
    }
}
