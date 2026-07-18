using CSharpFunctionalExtensions;
using HSoft.Boardgame.Models.GameSession.Request;
using HSoft.Boardgame.Models.GameSession.Response;

namespace HSoft.Boardgame.Mobile.Services;

public interface IGameSessionService
{
    Task<Result<GameSessionCreatedResponse>> CreateSessionAsync(CreateGameSessionRequest request);
    Task<Result<GameSessionUpdatedResponse>> UpdateSessionAsync(Guid id, UpdateGameSessionRequest request);
    Task<Result> DeleteSessionAsync(Guid id);
    Task<Result<List<GameSessionSearchResponse>>> SearchSessionsAsync(SearchGameSessionsRequest request);
    Task<Result<GameSessionDetailResponse>> GetGameSessionDetailAsync(Guid id);
}
