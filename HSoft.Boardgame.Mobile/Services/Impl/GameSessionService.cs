using System.Net.Http.Json;
using System.Text.Json;
using CSharpFunctionalExtensions;
using HSoft.Boardgame.Mobile.HttpAgents;
using HSoft.Boardgame.Models.Common;
using HSoft.Boardgame.Models.GameSession.Request;
using HSoft.Boardgame.Models.GameSession.Response;
using Refit;

namespace HSoft.Boardgame.Mobile.Services.Impl;

public sealed class GameSessionService : IGameSessionService
{
    private readonly IGameSessionApi _api;

    public GameSessionService(IGameSessionApi api)
    {
        _api = api;
    }

    public async Task<Result<GameSessionCreatedResponse>> CreateSessionAsync(CreateGameSessionRequest request)
    {
        try
        {
            var result = await _api.CreateSession(request);
            return Result.Success(result);
        }
        catch (ApiException ex)
        {
            return Result.Failure<GameSessionCreatedResponse>(ParseError(ex));
        }
        catch (HttpRequestException ex)
        {
            return Result.Failure<GameSessionCreatedResponse>($"Network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result.Failure<GameSessionCreatedResponse>(ex.Message);
        }
    }

    public async Task<Result<GameSessionUpdatedResponse>> UpdateSessionAsync(Guid id, UpdateGameSessionRequest request)
    {
        try
        {
            var result = await _api.UpdateSession(id, request);
            return Result.Success(result);
        }
        catch (ApiException ex)
        {
            return Result.Failure<GameSessionUpdatedResponse>(ParseError(ex));
        }
        catch (HttpRequestException ex)
        {
            return Result.Failure<GameSessionUpdatedResponse>($"Network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result.Failure<GameSessionUpdatedResponse>(ex.Message);
        }
    }

    public async Task<Result> DeleteSessionAsync(Guid id)
    {
        try
        {
            await _api.DeleteSession(id);
            return Result.Success();
        }
        catch (ApiException ex)
        {
            return Result.Failure(ParseError(ex));
        }
        catch (HttpRequestException ex)
        {
            return Result.Failure($"Network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public async Task<Result<List<GameSessionSearchResponse>>> SearchSessionsAsync(SearchGameSessionsRequest request)
    {
        try
        {
            var result = await _api.SearchSessions(request);
            return Result.Success(result);
        }
        catch (ApiException ex)
        {
            return Result.Failure<List<GameSessionSearchResponse>>(ParseError(ex));
        }
        catch (HttpRequestException ex)
        {
            return Result.Failure<List<GameSessionSearchResponse>>($"Network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result.Failure<List<GameSessionSearchResponse>>(ex.Message);
        }
    }

    public async Task<Result<GameSessionDetailResponse>> GetGameSessionDetailAsync(Guid id)
    {
        try
        {
            var result = await _api.GetGameSessionDetail(id);
            return Result.Success(result);
        }
        catch (ApiException ex)
        {
            return Result.Failure<GameSessionDetailResponse>(ParseError(ex));
        }
        catch (HttpRequestException ex)
        {
            return Result.Failure<GameSessionDetailResponse>($"Network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result.Failure<GameSessionDetailResponse>(ex.Message);
        }
    }

    private static string ParseError(ApiException ex)
    {
        if (!string.IsNullOrWhiteSpace(ex.Content))
        {
            try
            {
                var apiError = JsonSerializer.Deserialize<ApiErrorResponse>(
                    ex.Content,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (apiError is not null && !string.IsNullOrWhiteSpace(apiError.Message))
                {
                    return apiError.Message;
                }
            }
            catch
            {
                // Ignore deserialization failures; fall through to the default below
            }
        }

        return $"{(int)ex.StatusCode}: {ex.ReasonPhrase}";
    }
}
