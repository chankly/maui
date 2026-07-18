using HSoft.Boardgame.Api.Application.Commands.GameSession;
using HSoft.Boardgame.Api.Application.Queries;
using HSoft.Boardgame.Api.Infrastructure.Extensions;
using HSoft.Boardgame.Models.GameSession.Request;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HSoft.Boardgame.Api.Controllers;

[Route("api/gamesessions")]
[ApiController]
[Authorize]
public class GameSessionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public GameSessionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> CreateSession(
        [FromBody] CreateGameSessionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        var command = new CreateGameSessionCommand
        {
            UserId = userId,
            Title = request.Title,
            Description = request.Description,
            ScheduledAtUtc = request.ScheduledAtUtc,
            MaxPlayers = request.MaxPlayers
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        return BadRequest(result.Error);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateSession(
        Guid id,
        [FromBody] UpdateGameSessionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        var command = new UpdateGameSessionCommand
        {
            GameSessionId = id,
            UserId = userId,
            Title = request.Title,
            Description = request.Description,
            MaxPlayers = request.MaxPlayers,
            ScheduledAtUtc = request.ScheduledAtUtc
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        return BadRequest(result.Error);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSession(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        var command = new DeleteGameSessionCommand
        {
            GameSessionId = id,
            UserId = userId
        };

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsSuccess)
        {
            return NoContent();
        }

        return BadRequest(result.Error);
    }

    [HttpPost("search")]
    public async Task<IActionResult> SearchSessions(
        [FromBody] SearchGameSessionsRequest request,
        CancellationToken cancellationToken)
    {

        var result = await _mediator.Send(new SearchGameSessionsQuery(request.StartDateUtc, request.EndDateUtc), cancellationToken);

        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        return BadRequest(result.Error);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetGameSessionDetail(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetGameSessionDetailQuery
        {
            GameSessionId = id
        };

        var result = await _mediator.Send(query, cancellationToken);

        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        return NotFound(result.Error);
    }
}
