using System.Security.Claims;

namespace HSoft.Boardgame.Api.Infrastructure.Extensions
{
    public static class UserExtensions
    {
        public static Guid GetUserId(this ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedAccessException("No se pudo identificar al usuario autenticado.");
            }
            return userId;
        }
    }
}
