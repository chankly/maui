using HSoft.Boardgame.Api.Domain.Exceptions;

namespace HSoft.Boardgame.Api.Domain.Entities
{
    public class GameSession
    {
        private readonly List<GameSessionParticipant> _participants = new();

        public Guid Id { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string? Description { get; private set; }
        public DateTime ScheduledAtUtc { get; private set; }
        public int MaxPlayers { get; private set; }
        public Guid CreatedByUserId { get; private set; }
        public User? CreatedByUser { get; private set; }
        public DateTime CreatedAtUtc { get; private set; }
        public DateTime? UpdatedAtUtc { get; private set; }

        public IReadOnlyCollection<GameSessionParticipant> Participants => _participants.AsReadOnly();

        private GameSession() { }

        public static GameSession Create(
            Guid id,
            string title,
            string? description,
            DateTime scheduledAtUtc,
            int maxPlayers,
            Guid createdByUserId,
            DateTime createdAtUtc)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("El título es obligatorio.");

            if (maxPlayers <= 0)
                throw new DomainException("MaxPlayers debe ser mayor que 0.");

            if (scheduledAtUtc <= createdAtUtc)
                throw new DomainException("La partida no puede crearse en el pasado.");

            var session = new GameSession
            {
                Id = id,
                Title = title.Trim(),
                Description = description?.Trim(),
                ScheduledAtUtc = scheduledAtUtc,
                MaxPlayers = maxPlayers,
                CreatedByUserId = createdByUserId,
                CreatedAtUtc = createdAtUtc
            };

            session.AddParticipant(createdByUserId, createdAtUtc);

            return session;
        }

        public void Update(
            string title,
            string? description,
            DateTime scheduledAtUtc,
            int maxPlayers,
            Guid performedByUserId,
            DateTime updatedAtUtc)
        {
            EnsureCreatedBy(performedByUserId);

            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("El título es obligatorio.");

            if (maxPlayers <= 0)
                throw new DomainException("MaxPlayers debe ser mayor que 0.");

            if (scheduledAtUtc <= updatedAtUtc)
                throw new DomainException("La partida no puede quedar en el pasado.");

            if (maxPlayers < _participants.Count)
                throw new DomainException("No se puede reducir el aforo por debajo del número de participantes.");

            Title = title.Trim();
            Description = description?.Trim();
            ScheduledAtUtc = scheduledAtUtc;
            MaxPlayers = maxPlayers;
            UpdatedAtUtc = updatedAtUtc;
        }

        public void AddParticipant(Guid userId, DateTime joinedAtUtc)
        {
            if (userId == Guid.Empty)
                throw new DomainException("El userId es obligatorio.");

            if (HasParticipant(userId))
                throw new UserAlreadyJoinedGameSessionException();

            if (IsFull())
                throw new GameSessionFullException();

            _participants.Add(new GameSessionParticipant(Id, userId, joinedAtUtc));
        }

        public void RemoveParticipant(Guid userId)
        {
            var participant = _participants.FirstOrDefault(x => x.UserId == userId);
            if (participant is null)
                throw new DomainException("El usuario no está apuntado a la partida.");

            if (userId == CreatedByUserId)
                throw new CreatorCannotLeaveOwnGameSessionException();

            _participants.Remove(participant);
        }

        public bool HasParticipant(Guid userId)
            => _participants.Any(x => x.UserId == userId);

        public bool IsFull()
            => _participants.Count >= MaxPlayers;

        public void EnsureCreatedBy(Guid userId)
        {
            if (CreatedByUserId != userId)
                throw new DomainException("Solo el creador puede realizar esta operación.");
        }
    }
}
