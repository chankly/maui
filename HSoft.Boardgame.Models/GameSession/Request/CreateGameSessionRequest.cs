namespace HSoft.Boardgame.Models.GameSession.Request;

public class CreateGameSessionRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public int MaxPlayers { get; set; }
}
