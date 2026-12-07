using Viperball.DataServices.Services;
using Xunit;

namespace Viperball.DataServices.Tests;

public sealed class ResearchTests
{
    [Fact]
    public async Task RealExportSupportsRulesCommitteeResearchCuts()
    {
        await using var db = TestData.Context();
        await TestData.Ingestion(db).IngestAsync(TestData.Request());
        var research = new ResearchService(db);
        var filter = new ResearchFilter(2026, null, false);
        var teams = await research.GetTeamSummaryAsync(filter);
        var creighton = Assert.Single(teams, x => x.TeamName == "Creighton University");
        var marquette = Assert.Single(teams, x => x.TeamName == "Marquette University");
        Assert.Equal(1, creighton.Wins);
        Assert.Equal(45, creighton.PointsFor);
        Assert.Equal(1, marquette.Losses);
        Assert.Equal(9, marquette.PointsFor);
        Assert.NotEmpty(await research.GetSeasonTrendsAsync(filter));
        Assert.NotEmpty(await research.GetPlayFamiliesAsync(filter));
        Assert.NotEmpty(await research.GetKickingAsync(filter));
        Assert.NotEmpty(await research.GetDownConversionsAsync(filter));
        var csv = await research.ExportTeamSummaryCsvAsync(filter);
        Assert.Contains("Creighton University", csv);
        Assert.Contains("Yards Per Play", csv);
    }

    [Fact]
    public async Task CertifiedOnlyFilterExcludesReviewStateRecords()
    {
        await using var db = TestData.Context();
        await TestData.Ingestion(db).IngestAsync(TestData.Request());
        var research = new ResearchService(db);
        Assert.Empty(await research.GetTeamSummaryAsync(new ResearchFilter(null, null, true)));
    }
}
