namespace HSoft.Boardgame.Api.Domain.Entities
{
    public class User
    {
        private readonly List<RefreshToken> _refreshTokens = new();

        public Guid Id { get; private set; }

        public string GoogleSubjectId { get; private set; } = string.Empty;

        public string Email { get; private set; } = string.Empty;

        public string? DisplayName { get; private set; }

        public string? PhotoUrl { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        public DateTime? LastLoginAtUtc { get; private set; }

        public bool IsActive { get; private set; }

        public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

        private User() { }

        public static User Create(
            Guid id,
            string googleSubjectId,
            string email,
            string? displayName,
            string? photoUrl,
            DateTime utcNow)
        {
            return new User
            {
                Id = id,
                GoogleSubjectId = googleSubjectId,
                Email = email,
                DisplayName = displayName,
                PhotoUrl = photoUrl,
                CreatedAtUtc = utcNow,
                LastLoginAtUtc = utcNow,
                IsActive = true
            };
        }

        public void RegisterLogin(DateTime utcNow)
        {
            LastLoginAtUtc = utcNow;
        }

        public void UpdateDisplayName(string displayName)
        {
            DisplayName = displayName;
        }
    }
}
