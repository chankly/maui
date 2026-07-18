namespace HSoft.Boardgame.Models.GameSession.Request;

public class UpdateGameSessionRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MaxPlayers { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
}
