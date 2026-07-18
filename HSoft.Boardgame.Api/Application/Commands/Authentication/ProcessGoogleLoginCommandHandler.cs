using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Application.Configuration;
using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Api.Application.Services;
using HSoft.Boardgame.Api.Domain.Entities;
using HSoft.Boardgame.Models.User.Response;
using Mediator;
using Microsoft.Extensions.Options;

namespace HSoft.Boardgame.Api.Application.Commands.Authentication;

public class ProcessGoogleLoginCommandHandler
    : IRequestHandler<ProcessGoogleLoginCommand, Result<AuthenticatedResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly Serilog.ILogger _logger;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtOptions _jwtOptions;

    public ProcessGoogleLoginCommandHandler(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        Serilog.ILogger logger, IJwtTokenService jwtTokenService, IOptions<ApplicationOptions> applicationOptions)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _logger = logger;
        _jwtTokenService = jwtTokenService;
        _jwtOptions = applicationOptions.Value.JwtOptions!;
    }

    public async ValueTask<Result<AuthenticatedResponse>> Handle(
        ProcessGoogleLoginCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            var existingUser = await _userRepository.GetByGoogleSubjectIdAsync(
                command.GoogleSubjectId, cancellationToken);

            

            if (existingUser is not null)
            {
                var user = await GenerateExistingUserAsync(existingUser, cancellationToken);
                return Result.Success(user);
            }
            else
            {
                var newUser = await GenerateNewUserAsync(command, cancellationToken);
                return Result.Success(newUser);
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error processing Google login for subject {Subject}",
                command.GoogleSubjectId);

            return Result.Failure<AuthenticatedResponse>(
                "Ocurrió un error al procesar la autenticación con Google.");
        }
    }

    private async Task<AuthenticatedResponse> GenerateExistingUserAsync(Domain.Entities.User existingUser, CancellationToken cancellationToken)
    {
        var token = _jwtTokenService.GenerateToken(existingUser.Id, existingUser.Email);

        existingUser.RegisterLogin(DateTime.UtcNow);
        _userRepository.Update(existingUser);
        await _userRepository.SaveChangesAsync(cancellationToken);

        _logger.Information("User {UserId} logged in via Google", existingUser.Id);

        var user = new UserResponse(existingUser.Id, existingUser.Email, existingUser.DisplayName ?? existingUser.Email, false);
        var refreshTokenResult = await GenerateRefreshTokenAsync(user);
        return new AuthenticatedResponse(token, refreshTokenResult.Token, (int)TimeSpan.FromMinutes(_jwtOptions.ExpirationMinutes).TotalSeconds, user);
    }

    private async Task<AuthenticatedResponse> GenerateNewUserAsync(ProcessGoogleLoginCommand command, CancellationToken cancellationToken)
    {
        var newUser = Domain.Entities.User.Create(
            Guid.NewGuid(),
            command.GoogleSubjectId,
            command.Email,
            command.DisplayName,
            command.PhotoUrl,
            DateTime.UtcNow);
        await _userRepository.AddAsync(newUser, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        var token = _jwtTokenService.GenerateToken(newUser.Id, newUser.Email);

        _logger.Information("New user {UserId} created via Google", newUser.Id);
        var user = new UserResponse(newUser.Id, newUser.Email, newUser.DisplayName ?? newUser.Email, true);
        var refreshTokenResult = await GenerateRefreshTokenAsync(user);
        return new AuthenticatedResponse(token, refreshTokenResult.Token, (int)TimeSpan.FromMinutes(_jwtOptions.ExpirationMinutes).TotalSeconds, user);
    }

    private async Task<RefreshTokenGenerationResult> GenerateRefreshTokenAsync(UserResponse userResponse)
    {
        var generatedRefreshToken = _jwtTokenService.GenerateRefreshToken();

        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userResponse.UserId,
            Token = generatedRefreshToken.Token,
            CreatedAtUtc = generatedRefreshToken.CreatedAtUtc,
            ExpiresAtUtc = generatedRefreshToken.ExpiresAtUtc
        };

        await _refreshTokenRepository.AddAsync(refreshToken);

        return generatedRefreshToken;
    }
}
