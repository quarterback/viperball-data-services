using Microsoft.EntityFrameworkCore;
using Viperball.DataServices.Domain;
using Viperball.DataServices.Services;
using Xunit;

namespace Viperball.DataServices.Tests;

public sealed class IngestionAndAdministrationTests
{
    [Fact]
    public async Task RealExportCreatesNormalizedRecordsAndAuditHistory()
    {
        await using var db = TestData.Context();
        var result = await TestData.Ingestion(db).IngestAsync(TestData.Request());
        var game = await db.GameRecords.Include(x => x.TeamStats).Include(x => x.PlayerStats).Include(x => x.Plays).Include(x => x.Drives).Include(x => x.Exceptions).SingleAsync();
        Assert.False(result.IsDuplicate);
        Assert.Equal(GameStatus.NeedsReview, game.Status);
        Assert.Equal("Marquette University", game.HomeTeam);
        Assert.Equal("Creighton University", game.AwayTeam);
        Assert.Equal(9, game.HomeScore);
        Assert.Equal(45, game.AwayScore);
        Assert.Equal(2, game.TeamStats.Count);
        Assert.Equal(65, game.PlayerStats.Count);
        Assert.Equal(92, game.Plays.Count);
        Assert.Equal(15, game.Drives.Count);
        Assert.Contains(game.Exceptions, x => x.Code == "SCORE_ROLLBACK");
        Assert.Contains(db.AuditEvents, x => x.Action == "GameImported" && x.EntityId == game.Id.ToString());
        Assert.Equal(game.Id, await db.IngestionBatches.Select(x => x.GameRecordId).SingleAsync());
    }

    [Fact]
    public async Task SameSourceKeyAndPayloadIsIdempotent()
    {
        await using var db = TestData.Context();
        var ingestion = TestData.Ingestion(db);
        var first = await ingestion.IngestAsync(TestData.Request());
        var second = await ingestion.IngestAsync(TestData.Request());
        Assert.True(second.IsDuplicate);
        Assert.Equal(first.GameId, second.GameId);
        Assert.Equal(1, await db.GameRecords.CountAsync());
        Assert.Equal(2, await db.IngestionBatches.CountAsync());
        Assert.Equal(BatchStatus.Duplicate, await db.IngestionBatches.OrderBy(x => x.ReceivedAt).Select(x => x.Status).LastAsync());
    }

    [Fact]
    public async Task OpenErrorsBlockCertificationUntilExplicitlyWaived()
    {
        await using var db = TestData.Context();
        var ingestion = TestData.Ingestion(db);
        var result = await ingestion.IngestAsync(TestData.Request());
        var admin = new GameAdminService(db);
        await Assert.ThrowsAsync<InvalidDataException>(() => admin.CertifyAsync(result.GameId, "Approved", Operator.LocalAdmin));
        var open = await db.RecordExceptions.Where(x => x.Status == ExceptionStatus.Open).ToListAsync();
        foreach (var exception in open)
        {
            await admin.CloseExceptionAsync(exception.Id, true, "Historical marker reviewed and accepted.", Operator.LocalAdmin);
        }
        await admin.CertifyAsync(result.GameId, "Committee test certification.", Operator.LocalAdmin);
        var game = await db.GameRecords.SingleAsync();
        Assert.Equal(GameStatus.Certified, game.Status);
        Assert.Equal("local.admin", game.CertifiedBy);
        Assert.Equal(1, await db.CertificationRecords.CountAsync());
        Assert.Contains(db.AuditEvents, x => x.Action == "ExceptionWaived");
        Assert.Contains(db.AuditEvents, x => x.Action == "GameCertified");
    }

    [Fact]
    public async Task CorrectedPayloadCannotOverwriteSameSourceKey()
    {
        await using var db = TestData.Context();
        var ingestion = TestData.Ingestion(db);
        await ingestion.IngestAsync(TestData.Request());
        var request = TestData.Request() with { RawJson = TestData.SampleJson().Replace("\"seed\": null", "\"seed\": 42") };
        await Assert.ThrowsAsync<InvalidDataException>(() => ingestion.IngestAsync(request));
        Assert.Equal(1, await db.GameRecords.CountAsync());
        Assert.Equal(1, await db.IngestionBatches.CountAsync(x => x.Status == BatchStatus.Failed));
    }
}
