using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Models.User.Response;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.User;

public class UpdateDisplayNameCommandHandler
    : IRequestHandler<UpdateDisplayNameCommand, Result<UserResponse>>
{
    private readonly IUserRepository _repository;
    private readonly Serilog.ILogger _logger;

    public UpdateDisplayNameCommandHandler(
        IUserRepository repository,
        Serilog.ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async ValueTask<Result<UserResponse>> Handle(
        UpdateDisplayNameCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            var user = await _repository.GetByIdAsync(command.UserId, cancellationToken);

            user!.UpdateDisplayName(command.DisplayName);
            _repository.Update(user);
            await _repository.SaveChangesAsync(cancellationToken);

            _logger.Information(
                "DisplayName updated for user {UserId}",
                command.UserId);

            return Result.Success(new UserResponse(
                user.Id,
                user.Email,
                user.DisplayName ?? user.Email,
                false));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error updating display name for user {UserId}", command.UserId);
            return Result.Failure<UserResponse>(
                "Ocurrió un error al actualizar el nombre de usuario.");
        }
    }
}
