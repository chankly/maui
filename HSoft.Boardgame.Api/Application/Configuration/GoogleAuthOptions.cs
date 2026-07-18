namespace HSoft.Boardgame.Api.Application.Configuration
{
    public class GoogleAuthOptions
    {
        public const string SectionName = "GoogleAuthOptions";

        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string CallbackPath { get; set; }
        public List<string> Scopes { get; set; } = new();
    }
}
