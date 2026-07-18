namespace HSoft.Boardgame.Models.GameSession.Request
{
    public class SearchGameSessionsRequest
    {
        public required DateTime StartDateUtc { get; init; }
        public required DateTime EndDateUtc { get; init; }
    }
}
