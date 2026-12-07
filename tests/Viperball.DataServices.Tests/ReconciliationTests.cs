using System.Text.Json;
using Viperball.DataServices.Domain;
using Viperball.DataServices.Services;
using Xunit;

namespace Viperball.DataServices.Tests;

public sealed class ReconciliationTests
{
    [Fact]
    public void RealExportPreservesHistoricalScoreRollbackAsException()
    {
        using var document = JsonDocument.Parse(TestData.SampleJson());
        var findings = new ReconciliationService().Validate(document.RootElement, 9, 45);
        var rollback = Assert.Single(findings, x => x.Code == "SCORE_ROLLBACK");
        Assert.Equal(ExceptionSeverity.Error, rollback.Severity);
        Assert.Contains("Play 72", rollback.Message);
        Assert.DoesNotContain(findings, x => x.Code == "SCORE_FINAL_MISMATCH");
        Assert.DoesNotContain(findings, x => x.Code == "YARDS_RECONCILIATION");
    }

    [Fact]
    public void CleanScoreLedgerAndYardsProduceNoFindings()
    {
        const string json = """
        {
          "final_score": {"home": {"team":"Home","score":9}, "away":{"team":"Away","score":3}},
          "stats": {
            "home": {"total_yards":100,"rushing_yards":70,"kick_pass_yards":30,"drop_kicks_made":0,"drop_kicks_attempted":0,"place_kicks_made":0,"place_kicks_attempted":0,"kick_passes_completed":2,"kick_passes_attempted":3,"successful_laterals":1,"lateral_chains":1},
            "away": {"total_yards":80,"rushing_yards":60,"kick_pass_yards":20,"drop_kicks_made":0,"drop_kicks_attempted":0,"place_kicks_made":1,"place_kicks_attempted":1,"kick_passes_completed":1,"kick_passes_attempted":2,"successful_laterals":0,"lateral_chains":0}
          },
          "play_by_play": [
            {"play_number":1,"home_score":0,"away_score":3},
            {"play_number":2,"home_score":9,"away_score":3}
          ]
        }
        """;
        using var document = JsonDocument.Parse(json);
        var findings = new ReconciliationService().Validate(document.RootElement, 9, 3);
        Assert.Empty(findings);
    }

    [Fact]
    public void TotalYardsDoesNotAddLateralYardsAgain()
    {
        const string json = """
        {
          "stats": {
            "home": {"total_yards":100,"rushing_yards":70,"lateral_yards":40,"kick_pass_yards":30},
            "away": {"total_yards":80,"rushing_yards":60,"kick_pass_yards":20}
          },
          "play_by_play": []
        }
        """;
        using var document = JsonDocument.Parse(json);
        var findings = new ReconciliationService().Validate(document.RootElement, 0, 0);
        Assert.DoesNotContain(findings, x => x.Code == "YARDS_RECONCILIATION");
        Assert.Contains(findings, x => x.Code == "PLAYS_MISSING");
    }
}
