using HSoft.Boardgame.Api.Application.Commands.Authentication;
using HSoft.Boardgame.Models.RefreshToken.Request;
using HSoft.Boardgame.Models.User.Response;
using Mediator;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace HSoft.Boardgame.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [AllowAnonymous]
    [HttpGet("google/login")]
    public IActionResult GoogleLogin([FromQuery] string? callbackUri = null)
    {
        var redirectUrl = Url.Action(nameof(GoogleCallback), "Auth", new { callbackUri });

        var properties = new AuthenticationProperties
        {
            RedirectUri = redirectUrl
        };

        return Challenge(properties, "Google");
    }

    [AllowAnonymous]
    [HttpGet("google/callback")]
    public async Task<IActionResult> GoogleCallback([FromQuery] string callbackUri, CancellationToken cancellationToken)
    {
        var authenticated = await HttpContext.AuthenticateAsync("External");
        if (!authenticated.Succeeded || authenticated.Principal is null)
        {
            return Unauthorized("No se pudo autenticar al usuario con Google.");
        }

        var principal = authenticated.Principal;
        var googleSubjectId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = principal.FindFirstValue(ClaimTypes.Email);
        var displayName = principal.FindFirstValue(ClaimTypes.Name);
        var photoUrl = principal.FindFirstValue("picture");

        var command = new ProcessGoogleLoginCommand
        {
            GoogleSubjectId = googleSubjectId ?? string.Empty,
            Email = email ?? string.Empty,
            DisplayName = displayName,
            PhotoUrl = photoUrl
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsSuccess)
        {
            await HttpContext.SignOutAsync("External");
            
            var successCallbackUri = BuildSuccessCallbackUri(callbackUri, result.Value);
            return Redirect(successCallbackUri);
        }

        return Redirect(BuildErrorCallbackUri(
           callbackUri,
           "app_login_failed",
           result.Error ?? "No se pudo completar el login."));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
    [FromBody] RefreshTokenRequest request,
    CancellationToken cancellationToken)
    {
        var command = new CreateTokenFromRefreshTokenCommand(request.RefreshToken);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        return Problem(detail: result.Error);
    }

    private static string BuildSuccessCallbackUri(string callbackUri, AuthenticatedResponse response)
    {
        var query = new Dictionary<string, string?>
        {
            ["accessToken"] = response.AccessToken,
            ["refreshToken"] = response.RefreshToken,
            ["expiresIn"] = response.ExpiresIn.ToString(),
            ["userId"] = response.User.UserId.ToString(),
            ["email"] = response.User.Email,
            ["name"] = response.User.Name,
            ["isNew"] = response.User.IsNew.ToString()
        };
        
        return QueryHelpers.AddQueryString(callbackUri, query);
    }

    private static string BuildErrorCallbackUri(string callbackUri, string error, string? errorDescription = null)
    {
        var query = new Dictionary<string, string?>
        {
            ["error"] = error,
            ["errorDescription"] = errorDescription
        };

        return QueryHelpers.AddQueryString(callbackUri, query);
    }
}
