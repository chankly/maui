namespace HSoft.Boardgame.Api.Domain.Entities
{
    public class GameSessionParticipant
    {
        public Guid GameSessionId { get; private set; }
        public Guid UserId { get; private set; }
        public DateTime JoinedAtUtc { get; private set; }

        public User? User { get; private set; }

        private GameSessionParticipant() { }

        internal GameSessionParticipant(Guid gameSessionId, Guid userId, DateTime joinedAtUtc)
        {
            GameSessionId = gameSessionId;
            UserId = userId;
            JoinedAtUtc = joinedAtUtc;
        }
    }
}
