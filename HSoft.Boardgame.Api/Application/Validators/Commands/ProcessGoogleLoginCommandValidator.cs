using FluentValidation;
using HSoft.Boardgame.Api.Application.Commands.Authentication;

namespace HSoft.Boardgame.Api.Application.Validators.Commands;

public class ProcessGoogleLoginCommandValidator : AbstractValidator<ProcessGoogleLoginCommand>
{
    public ProcessGoogleLoginCommandValidator()
    {
        RuleFor(x => x.GoogleSubjectId)
            .NotEmpty()
            .WithMessage("El identificador de Google es obligatorio.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El email es obligatorio.")
            .EmailAddress()
            .WithMessage("El email no tiene un formato válido.");
    }
}
