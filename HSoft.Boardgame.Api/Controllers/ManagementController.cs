using HSoft.Boardgame.Api.Application.Commands.Migrations;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HSoft.Boardgame.Api.Controllers
{
    [Route("api/[controller]")]
    [AllowAnonymous]
    [ApiController]
    public class ManagementController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ManagementController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("migrations/apply")]
        public async Task<IActionResult> ApplyMigrations(CancellationToken cancellationToken)
        {
            var response = await _mediator.Send(new MigrationCommand(), cancellationToken);

            if (response.IsFailure) return Problem(detail: response.Error);

            return Ok();
        }
    }
}
