using HSoft.Boardgame.Api.Application.Configuration;
using HSoft.Boardgame.Api.Application.IoC;
using HSoft.Boardgame.Api.Infrastructure.ExceptionHandlers;
using HSoft.Boardgame.Api.Infrastructure.IoC;
using HSoft.Boardgame.Api.Persistence;
using HSoft.Boardgame.Api.Persistence.IoC;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, config) =>
    config
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithEnvironmentName()
        .Enrich.WithThreadId(),
    writeToProviders: false);

builder.Services.AddOptions();
builder.Services.Configure<ApplicationOptions>(builder.Configuration);
builder.Services.RegisterMediator();
builder.Services.AddValidators();
builder.Services.RegisteredServices();
builder.Services.AddConfiguredControllers(builder.Configuration);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;

    // Para entornos de desarrollo/túneles/proxies donde no quieres restringir
    // por ahora qué proxy es de confianza:
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddAuthentication(builder);
builder.Services.RegisterRepositories();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddOpenApi();


var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        // Personalizar título
        options.WithTitle("Mi API - Documentación");

        // Cambiar el tema (DeepSpace es muy popular)
        options.WithTheme(ScalarTheme.DeepSpace);

        // Generar ejemplos de código en C# con HttpClient
        options.WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync();
