using System.Text.Json;
using Viperball.DataServices.Domain;

namespace Viperball.DataServices.Services;

public sealed record ValidationFinding(string Code, ExceptionSeverity Severity, string Message);

public sealed class ReconciliationService
{
    public IReadOnlyList<ValidationFinding> Validate(JsonElement root, decimal homeScore, decimal awayScore)
    {
        var findings = new List<ValidationFinding>();
        ValidateScore("home", homeScore, findings);
        ValidateScore("away", awayScore, findings);

        if (!root.TryGetProperty("stats", out var stats) || stats.ValueKind != JsonValueKind.Object)
        {
            findings.Add(new("STATS_MISSING", ExceptionSeverity.Error, "The export has no team stats object."));
        }
        else
        {
            foreach (var side in new[] { "home", "away" })
            {
                var teamStats = ViperballJson.Side(stats, side, side);
                if (teamStats is null)
                {
                    var finalScore = root.GetProperty("final_score");
                    var teamName = ViperballJson.String(finalScore.GetProperty(side), "team", side);
                    teamStats = ViperballJson.Side(stats, side, teamName);
                }

                if (teamStats is null)
                {
                    findings.Add(new("TEAM_STATS_MISSING", ExceptionSeverity.Error, $"The {side} team has no stats record."));
                    continue;
                }

                ValidateTeamStats(side, teamStats.Value, findings);
            }
        }

        if (!root.TryGetProperty("play_by_play", out var plays) || plays.ValueKind != JsonValueKind.Array || plays.GetArrayLength() == 0)
        {
            findings.Add(new("PLAYS_MISSING", ExceptionSeverity.Warning, "No play-by-play records were supplied. Score reconciliation is limited to the final score."));
            return findings;
        }

        var previousHome = 0m;
        var previousAway = 0m;
        var snapshots = 0;
        foreach (var play in plays.EnumerateArray())
        {
            var home = ViperballJson.NullableDecimal(play, "home_score");
            var away = ViperballJson.NullableDecimal(play, "away_score");
            if (home is null || away is null)
            {
                continue;
            }

            snapshots++;
            if (home < previousHome || away < previousAway)
            {
                var playNumber = ViperballJson.Int(play, "play_number", snapshots);
                findings.Add(new(
                    "SCORE_ROLLBACK",
                    ExceptionSeverity.Error,
                    $"Play {playNumber} lowers the scoreboard from {previousHome}-{previousAway} to {home}-{away}. Confirm whether this is a historical marker or a source correction."));
            }

            previousHome = home.Value;
            previousAway = away.Value;
        }

        if (snapshots != plays.GetArrayLength())
        {
            findings.Add(new("SCORE_SNAPSHOTS_MISSING", ExceptionSeverity.Warning, $"{plays.GetArrayLength() - snapshots} plays have no complete score snapshot."));
        }

        if (snapshots > 0 && (previousHome != homeScore || previousAway != awayScore))
        {
            findings.Add(new(
                "SCORE_FINAL_MISMATCH",
                ExceptionSeverity.Error,
                $"The final score {homeScore}-{awayScore} does not match the last play snapshot {previousHome}-{previousAway}."));
        }

        return findings;
    }

    private static void ValidateScore(string side, decimal score, List<ValidationFinding> findings)
    {
        if (score < 0 || score % 0.5m != 0)
        {
            findings.Add(new("SCORE_FORMAT", ExceptionSeverity.Error, $"The {side} score {score} is negative or is not in half-point increments."));
        }
    }

    private static void ValidateTeamStats(string side, JsonElement stats, List<ValidationFinding> findings)
    {
        var total = ViperballJson.Decimal(stats, "total_yards");
        var rushing = ViperballJson.Decimal(stats, "rushing_yards");
        var kickPass = ViperballJson.Decimal(stats, "kick_pass_yards");
        var difference = Math.Abs(total - rushing - kickPass);
        if (difference > 0.11m)
        {
            findings.Add(new(
                "YARDS_RECONCILIATION",
                ExceptionSeverity.Error,
                $"The {side} total yards {total} differ from rushing yards plus kick-pass yards {rushing + kickPass} by {difference}. Lateral yards remain inside rushing yards and are not added again."));
        }

        ValidateMadeNotAboveAttempts(side, stats, "drop_kicks_made", "drop_kicks_attempted", findings);
        ValidateMadeNotAboveAttempts(side, stats, "place_kicks_made", "place_kicks_attempted", findings);
        ValidateMadeNotAboveAttempts(side, stats, "kick_passes_completed", "kick_passes_attempted", findings);
        ValidateMadeNotAboveAttempts(side, stats, "successful_laterals", "lateral_chains", findings);
    }

    private static void ValidateMadeNotAboveAttempts(string side, JsonElement stats, string madeField, string attemptField, List<ValidationFinding> findings)
    {
        var made = ViperballJson.Int(stats, madeField);
        var attempts = ViperballJson.Int(stats, attemptField);
        if (made > attempts)
        {
            findings.Add(new("STAT_COUNT_INVALID", ExceptionSeverity.Error, $"The {side} {madeField} value {made} exceeds {attemptField} value {attempts}."));
        }
    }
}
