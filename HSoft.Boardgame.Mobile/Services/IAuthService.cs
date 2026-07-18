

using HSoft.Boardgame.Models.User.Response;

namespace HSoft.Boardgame.Mobile.Services
{
    public interface IAuthService
    {
        Task<AuthenticatedResponse> LoginWithGoogleAsync(CancellationToken cancellationToken = default);

        Task LogoutAsync();
    }
}
