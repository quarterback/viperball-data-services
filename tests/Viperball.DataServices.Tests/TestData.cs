using Microsoft.EntityFrameworkCore;
using Viperball.DataServices.Data;
using Viperball.DataServices.Services;

namespace Viperball.DataServices.Tests;

internal static class TestData
{
    public static string SamplePath => Path.Combine(AppContext.BaseDirectory, "Samples", "creighton-at-marquette.json");
    public static string SampleJson() => File.ReadAllText(SamplePath);

    public static ViperballDbContext Context()
    {
        var options = new DbContextOptionsBuilder<ViperballDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new ViperballDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static IngestGameRequest Request(Operator? operatorUser = null) => new(
        SampleJson(),
        "creighton-at-marquette.json",
        "Viperball",
        2026,
        null,
        "test:creighton-at-marquette",
        null,
        null,
        operatorUser ?? Operator.LocalAdmin);

    public static GameIngestionService Ingestion(ViperballDbContext db) => new(db, new ReconciliationService());
}
