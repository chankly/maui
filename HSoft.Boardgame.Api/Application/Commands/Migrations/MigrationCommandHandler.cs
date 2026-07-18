using CSharpFunctionalExtensions;
using HSoft.Boardgame.Api.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HSoft.Boardgame.Api.Application.Commands.Migrations;

public class MigrationCommandHandler : IRequestHandler<MigrationCommand, Result>
{
    private readonly AppDbContext _context;
    private readonly Serilog.ILogger _logger;

    public MigrationCommandHandler(AppDbContext context, Serilog.ILogger logger)
    {
        _context = context;
        _logger = logger;
    }

    public async ValueTask<Result> Handle(MigrationCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var pending = await _context.Database.GetPendingMigrationsAsync(cancellationToken);
            var pendingList = pending.ToList();

            _logger.Information("Applying {Count} pending migration(s): {Migrations}",
                pendingList.Count, string.Join(", ", pendingList));

            await _context.Database.MigrateAsync(cancellationToken);

            _logger.Information("Migrations applied successfully");

            return Result.Success();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "An error occurred while applying migrations");

            return Result.Failure(ex.Message);
        }
    }
}
