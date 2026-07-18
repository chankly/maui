using HSoft.Boardgame.Models.GameSession.Request;
using HSoft.Boardgame.Models.GameSession.Response;
using Refit;

namespace HSoft.Boardgame.Mobile.HttpAgents;

public interface IGameSessionApi
{
    [Post("/api/gamesessions")]
    Task<GameSessionCreatedResponse> CreateSession([Body] CreateGameSessionRequest request);

    [Put("/api/gamesessions/{id}")]
    Task<GameSessionUpdatedResponse> UpdateSession(Guid id, [Body] UpdateGameSessionRequest request);

    [Delete("/api/gamesessions/{id}")]
    Task DeleteSession(Guid id);

    [Post("/api/gamesessions/search")]
    Task<List<GameSessionSearchResponse>> SearchSessions([Body] SearchGameSessionsRequest request);

    [Get("/api/gamesessions/{id}")]
    Task<GameSessionDetailResponse> GetGameSessionDetail(Guid id);
}
