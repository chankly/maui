using HSoft.Boardgame.Api.Application.Repositories;
using HSoft.Boardgame.Api.Persistence.Repositories;

namespace HSoft.Boardgame.Api.Persistence.IoC
{
    public static class PersistenceServiceCollection
    {
        public static void RegisterRepositories(this IServiceCollection services)
        {
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IGameSessionRepository, GameSessionRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        }
    }
}
