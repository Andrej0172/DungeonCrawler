using Microsoft.EntityFrameworkCore;
using Game.Api.Middleware;
using Game.Api.Services;
using Game.Domain;

namespace Game.Features;

public static class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        ConfigureServices(builder);

        var app = builder.Build();
        Configure(app);

        app.Run();
    }

    private static void Configure(WebApplication app)
    {
        // Volgorde is belangrijk: eerst fouten opvangen, dan loggen, dan routes.
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseMiddleware<RequestLoggingMiddleware>();

        if (app.Environment.IsDevelopment())
        {
            ApplyMigrations(app);
        }

        app.MapControllers();
    }

    private static void ConfigureServices(WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration
            .GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        builder.Services.AddDbContext<GameDbContext>(options =>
        {
            options.UseLazyLoadingProxies();
            // Vaste serverversie in plaats van AutoDetect: dan start de API ook
            // als MySQL (nog) niet draait, en geeft /api/game/status dat netjes aan.
            options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 0)));
        });

        builder.Services.AddScoped<GameService>();
        builder.Services.AddScoped<MovementService>();
        builder.Services.AddScoped<CombatService>();

        // Eén gedeelde Random (Random.Shared is thread-safe) voor de gevechten.
        builder.Services.AddSingleton(Random.Shared);

        builder.Services.AddControllers();
        builder.Services.AddRouting(options => options.LowercaseUrls = true);

        // Nette foutmeldingen (ProblemDetails) en centrale exception-afhandeling.
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GameExceptionHandler>();
    }

    // Extra: voert in Development openstaande migrations automatisch uit bij het starten,
    // zodat je niet handmatig "dotnet ef database update" hoeft te draaien.
    // Lukt het niet (MySQL staat uit), dan start de API toch en meldt hij het in de log.
    private static void ApplyMigrations(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
        try
        {
            db.Database.Migrate();
            DbSeeder.Seed(db);   // levels en vijanden invullen als die tabellen nog leeg zijn
            app.Logger.LogInformation("Database is up-to-date.");
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning("Database niet bijgewerkt: {Message}. Draait MySQL en klopt de connection string?",
                ex.Message);
        }
    }
}
