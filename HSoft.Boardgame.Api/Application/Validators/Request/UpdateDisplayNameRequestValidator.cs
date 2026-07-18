using FluentValidation;
using HSoft.Boardgame.Models.User.Request;

namespace HSoft.Boardgame.Api.Application.Validators.Request;

public class UpdateDisplayNameRequestValidator : AbstractValidator<UpdateDisplayNameRequest>
{
    public UpdateDisplayNameRequestValidator()
    {
        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .WithMessage("El nombre de usuario es obligatorio.")
            .MaximumLength(100)
            .WithMessage("El nombre de usuario no puede superar los 100 caracteres.");
    }
}
