using HSoft.Boardgame.Api.Application.Commands.User;
using HSoft.Boardgame.Api.Infrastructure.Extensions;
using HSoft.Boardgame.Models.User.Request;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HSoft.Boardgame.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UserController : ControllerBase
    {
        private readonly IMediator _mediator;

        public UserController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPut("me/displayname")]
        public async Task<IActionResult> UpdateDisplayName(
            [FromBody] UpdateDisplayNameRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();

            var command = new UpdateDisplayNameCommand
            {
                UserId = userId,
                DisplayName = request.DisplayName
            };

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsSuccess)
            {
                return Ok(result.Value);
            }

            return BadRequest(result.Error);
        }
    }
}
