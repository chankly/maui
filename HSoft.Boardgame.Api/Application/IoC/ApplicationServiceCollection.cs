using FluentValidation;
using HSoft.Boardgame.Api.Application.Behaviors;
using HSoft.Boardgame.Api.Application.Queries;
using HSoft.Boardgame.Api.Application.Services;
using Mediator;

namespace HSoft.Boardgame.Api.Application.IoC
{
    public static class ApplicationServiceExtensions
    {
        public static void RegisterMediator(this IServiceCollection services)
        {
            services.AddMediator(options =>
            {
                options.Namespace = "HSoft.Boardgame.Api";
                options.ServiceLifetime = ServiceLifetime.Scoped;
                options.GenerateTypesAsInternal = true;
                options.NotificationPublisherType = typeof(ForeachAwaitPublisher);
                // Domain assembly must be included so the source generator can match
                // INotificationHandler<T> implementations to the notification types they handle.
                options.Assemblies = [typeof(ApplicationServiceExtensions).Assembly];
                options.PipelineBehaviors = [typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>)];
                options.StreamPipelineBehaviors = [];
            });
        }

        public static void AddValidators(this IServiceCollection services)
        {
            services.AddValidatorsFromAssemblyContaining<GetGameSessionDetailQuery>();
        }

        public static void RegisteredServices(this IServiceCollection services)
        {
            services.AddScoped<IJwtTokenService, JwtTokenService>();
        }
    }
}
