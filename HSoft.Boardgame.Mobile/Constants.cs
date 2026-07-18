namespace HSoft.Boardgame.Mobile
{
    public class Constants
    {
        public class PreferencesKeys
        {
            public const string AuthenticatedUser = "AuthenticatedUser";
        }

        public class AuthKeys
        {
            public const string ApiBaseUrl = "https://12nl7nvd-7226.uks1.devtunnels.ms";
            public const string GoogleLoginEndpoint = $"{ApiBaseUrl}/auth/google/login";

            public const string CallbackScheme = "com.hsoft.boardgame";
            public const string CallbackHost = "auth-callback";
            public const string CallbackUri = $"{CallbackScheme}://{CallbackHost}";
        }
    }
}
