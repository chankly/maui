namespace HSoft.Boardgame.Api.Application.Configuration
{
    public sealed class RefreshTokenOptions
    {
        public const string SectionName = "RefreshTokenOptions";

        public int ExpirationDays { get; set; } = 30;

        public int TokenSizeInBytes { get; set; } = 64;
    }
}
