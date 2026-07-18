using CSharpFunctionalExtensions;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Queries;

public record SearchGameSessionsQuery : IRequest<Result<List<Models.GameSession.Response.GameSessionSearchResponse>>>
{
    public SearchGameSessionsQuery(DateTime startDateUtc, DateTime endDateUtc)
    {
        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
    }

    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
}
