using Mediator;
using System.Diagnostics;

namespace HSoft.Boardgame.Api.Application.Behaviors
{
    public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
    {
        private readonly Serilog.ILogger _logger;
        public LoggingBehavior(Serilog.ILogger logger)
            => _logger = logger;

        public async ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)
        {
            var sw = Stopwatch.StartNew();

            _logger.Debug($"Handling {typeof(TRequest).Name}");
            var response = await next(message, cancellationToken);
            sw.Stop();

            _logger.Debug($"Finished handled {typeof(TRequest).Name} in [{sw.ElapsedMilliseconds}] ms");

            return response;
        }
    }
}
