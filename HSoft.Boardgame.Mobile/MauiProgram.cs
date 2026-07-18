using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Markup;
using HSoft.Boardgame.Mobile.HttpAgents;
using HSoft.Boardgame.Mobile.Services;
using HSoft.Boardgame.Mobile.Services.Impl;
using HSoft.Boardgame.Mobile.Services.Mock;
using HSoft.Boardgame.Mobile.ViewModels;
using HSoft.Boardgame.Mobile.ViewModels.Game;
using HSoft.Boardgame.Mobile.Views;
using HSoft.Boardgame.Mobile.Views.Game;
using Microsoft.Extensions.Logging;
using Refit;
using Syncfusion.Maui.Toolkit.Hosting;

namespace HSoft.Boardgame.Mobile
{
    public static class MauiProgram
    {        
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiCommunityToolkit()
                .UseMauiCommunityToolkitMarkup()                
                .UseMauiApp<App>()
                .ConfigureSyncfusionToolkit()
                .RegisterViewModels()
                .RegisterServices()
                .RegisterViewModels()
                .RegisterViews()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        private static MauiAppBuilder RegisterViewModels(this MauiAppBuilder builder)
        {
            builder.Services.AddScoped<LoginViewModel>();
            builder.Services.AddScoped<GameFormViewModel>();
            builder.Services.AddScoped<GameMainViewModel>();
            builder.Services.AddScoped<GameDetailViewModel>();
            return builder;
        }

        private static MauiAppBuilder RegisterServices(this MauiAppBuilder builder)
        {
            builder.Services.AddSingleton(_ = Preferences.Default);
            builder.Services.AddSingleton<INavigationService, NavigationService>();
            //builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddSingleton<IAuthService, AuthServiceMock>();
            builder.Services.AddTransient<AuthenticatedHttpMessageHandler>();
            builder.Services
                .AddRefitClient<IGameSessionApi>()
                .ConfigureHttpClient(c => c.BaseAddress = new Uri(Constants.AuthKeys.ApiBaseUrl))
                .AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

            builder.Services.AddScoped<IGameSessionService, GameSessionService>();

            return builder;
        }

        private static MauiAppBuilder RegisterViews(this MauiAppBuilder builder)
        {            
            builder.Services.AddScoped<LoginView>();
            builder.Services.AddScoped<GameMainView>();
            builder.Services.AddScoped<GameFormView>();
            builder.Services.AddScoped<GameDetailView>();
            return builder;
        }
    }
}
