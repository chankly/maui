using CSharpFunctionalExtensions;
using HSoft.Boardgame.Models.User.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.User;

public record UpdateDisplayNameCommand : IRequest<Result<UserResponse>>
{
    public required Guid UserId { get; init; }
    public required string DisplayName { get; init; }
}
