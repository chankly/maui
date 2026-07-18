using FluentValidation;
using HSoft.Boardgame.Api.Application.Queries;

namespace HSoft.Boardgame.Api.Application.Validators.Queries;

public class SearchGameSessionsQueryValidator : AbstractValidator<SearchGameSessionsQuery>
{
    public SearchGameSessionsQueryValidator()
    {
        RuleFor(x => x.StartDateUtc.Date)
            .Must(startDate => startDate >= DateTime.UtcNow.Date)
            .WithMessage("La fecha de inicio no puede ser anterior al día actual.");

        RuleFor(x => x.EndDateUtc)
            .GreaterThan(x => x.StartDateUtc)
            .WithMessage("La fecha de fin debe ser posterior a la fecha de inicio.");
    }
}
