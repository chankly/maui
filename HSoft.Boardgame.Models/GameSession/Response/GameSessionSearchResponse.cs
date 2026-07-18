namespace HSoft.Boardgame.Models.GameSession.Response;

public class GameSessionSearchResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime ScheduledAtUtc { get; set; }
    public bool IsFull { get; set; }
}
