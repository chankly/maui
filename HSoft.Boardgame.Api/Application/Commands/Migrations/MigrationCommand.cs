using CSharpFunctionalExtensions;
using Mediator;

namespace HSoft.Boardgame.Api.Application.Commands.Migrations;

public record MigrationCommand : IRequest<Result> { }