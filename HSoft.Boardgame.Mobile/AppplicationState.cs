using HSoft.Boardgame.Models.User.Response;

namespace HSoft.Boardgame.Mobile
{
    public static class ApplicationState
    {
        public static AuthenticatedResponse AuthenticatedUser { get; set; }

        public static void SetUser(AuthenticatedResponse userResponse)
        {
            AuthenticatedUser = userResponse;
        }
    }
}
