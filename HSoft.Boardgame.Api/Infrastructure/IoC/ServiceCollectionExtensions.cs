using HSoft.Boardgame.Api.Application.Configuration;
using HSoft.Boardgame.Api.Infrastructure.Filters;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;

namespace HSoft.Boardgame.Api.Infrastructure.IoC
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddConfiguredControllers(this IServiceCollection services, ConfigurationManager configuration)
        {
            services.AddControllers(opt =>
            {
                var policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
                opt.Filters.Add(new AuthorizeFilter(policy));

                opt.Filters.Add(typeof(FluentValidationFilter));
            })
            .AddJsonOptions(opt =>
            {
                opt.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
                opt.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

            services.AddEndpointsApiExplorer();
            services.Configure<RouteOptions>(options => options.LowercaseUrls = true);
            return services;
        }

        public static void AddAuthentication(this IServiceCollection services, WebApplicationBuilder builder)
        {
            var googleAuth = builder.Configuration
                                    .GetSection(GoogleAuthOptions.SectionName)
                                    .Get<GoogleAuthOptions>() ?? new GoogleAuthOptions();

            var jwtOptions = builder.Configuration
                                    .GetSection(JwtOptions.SectionName)
                                    .Get<JwtOptions>() ?? new JwtOptions();

            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddCookie("External")
                .AddGoogle("Google", options =>
                {
                    options.ClientId = googleAuth.ClientId;
                    options.ClientSecret = googleAuth.ClientSecret;
                    options.CallbackPath = googleAuth.CallbackPath;

                    options.SignInScheme = "External";

                    options.Scope.Clear();
                    foreach (var scope in googleAuth.Scopes)
                    {
                        options.Scope.Add(scope);
                    }

                    options.SaveTokens = true;
                })
                .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    options.RequireHttpsMetadata = true;
                    options.SaveToken = true;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtOptions.Issuer,

                        ValidateAudience = true,
                        ValidAudience = jwtOptions.Audience,

                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),

                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    };
                });

            builder.Services.AddAuthorization();
        }
    }
}
