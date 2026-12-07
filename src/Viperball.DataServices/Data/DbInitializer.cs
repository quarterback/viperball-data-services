using Microsoft.EntityFrameworkCore;
using Viperball.DataServices.Services;

namespace Viperball.DataServices.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<ViperballDbContext>();
        var logger = provider.GetRequiredService<ILogger<ViperballDbContext>>();
        if (db.Database.IsRelational())
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await db.Database.MigrateAsync();
                    break;
                }
                catch (Exception exception) when (attempt < 30)
                {
                    logger.LogWarning(exception, "SQL Server is not ready. Migration attempt {Attempt} of 30 failed.", attempt);
                    await Task.Delay(TimeSpan.FromSeconds(2));
                }
            }
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }

        var configuration = provider.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue<bool>("SeedData:LoadSample") || await db.GameRecords.AnyAsync())
        {
            return;
        }

        var environment = provider.GetRequiredService<IWebHostEnvironment>();
        var configuredPath = configuration["SeedData:SamplePath"] ?? "samples/creighton-at-marquette.json";
        var path = Path.IsPathRooted(configuredPath) ? configuredPath : Path.Combine(environment.ContentRootPath, configuredPath);
        if (!File.Exists(path))
        {
            logger.LogWarning("The configured sample file {Path} does not exist.", path);
            return;
        }

        var ingestion = provider.GetRequiredService<GameIngestionService>();
        await ingestion.IngestAsync(new IngestGameRequest(
            await File.ReadAllTextAsync(path),
            Path.GetFileName(path),
            "Viperball",
            2026,
            null,
            "example:creighton-at-marquette:2026-02-15",
            null,
            null,
            Operator.System));
        logger.LogInformation("Loaded the real Creighton at Marquette Viperball export as demonstration data.");
    }
}
