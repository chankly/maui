namespace HSoft.Boardgame.Models.GameSession.Response;

public class GameSessionDetailResponse
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public bool IsFull { get; set; }

    public UserInfo Owner { get; set; } = null!;
    public List<ParticipantInfo> Participants { get; set; } = new();
}

public class UserInfo
{
    public Guid Id { get; set; }
    public string? DisplayName { get; set; }
    public string Email { get; set; } = string.Empty;
}

public class ParticipantInfo
{
    public Guid UserId { get; set; }
    public string? DisplayName { get; set; }
    public string Email { get; set; } = string.Empty;
    public DateTime JoinedAtUtc { get; set; }
}
