using CSharpFunctionalExtensions;
using HSoft.Boardgame.Models.User.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.Authentication;

public record ProcessGoogleLoginCommand : IRequest<Result<AuthenticatedResponse>>
{
    public required string GoogleSubjectId { get; init; }
    public required string Email { get; init; }
    public string? DisplayName { get; init; }
    public string? PhotoUrl { get; init; }
}
