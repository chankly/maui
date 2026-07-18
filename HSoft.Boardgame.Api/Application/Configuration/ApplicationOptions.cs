namespace HSoft.Boardgame.Api.Application.Configuration
{
    public class ApplicationOptions
    {
        public GoogleAuthOptions? GoogleAuth { get; set; }

        public JwtOptions? JwtOptions { get; set; }

        public RefreshTokenOptions? RefreshTokenOptions { get; set; }
    }
}
