using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Viperball.DataServices.Data;
using Viperball.DataServices.Domain;

namespace Viperball.DataServices.Services;

public sealed class GameIngestionService(ViperballDbContext db, ReconciliationService reconciliation)
{
    public const int MaximumPayloadBytes = 10 * 1024 * 1024;

    public async Task<IngestGameResult> IngestAsync(IngestGameRequest request, CancellationToken cancellationToken = default)
    {
        request.Operator.Require("Records.Admin");
        if (string.IsNullOrWhiteSpace(request.RawJson) || Encoding.UTF8.GetByteCount(request.RawJson) > MaximumPayloadBytes)
        {
            throw new InvalidDataException("The JSON payload is empty or exceeds the 10 MB limit.");
        }

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.RawJson))).ToLowerInvariant();
        var batch = new IngestionBatch
        {
            SourceFileName = Path.GetFileName(request.SourceFileName),
            SourceSystem = string.IsNullOrWhiteSpace(request.SourceSystem) ? "Viperball" : request.SourceSystem.Trim(),
            PayloadHash = hash,
            ReceivedBy = request.Operator.Name
        };
        db.IngestionBatches.Add(batch);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            using var document = JsonDocument.Parse(request.RawJson, new JsonDocumentOptions { MaxDepth = 128 });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("final_score", out var finalScore))
            {
                throw new InvalidDataException("The export must be a Viperball game object with final_score.home and final_score.away.");
            }

            var (homeTeam, homeScore) = ReadFinalSide(finalScore, "home", request.HomeTeamOverride);
            var (awayTeam, awayScore) = ReadFinalSide(finalScore, "away", request.AwayTeamOverride);
            if (string.Equals(homeTeam, awayTeam, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Home and away teams must be different.");
            }

            var sourceKey = FirstNonBlank(
                request.SourceKey,
                ViperballJson.String(root, "game_id"),
                ViperballJson.String(root, "source_key"),
                $"sha256:{hash}")!;

            var existing = await db.GameRecords.Include(x => x.Exceptions)
                .SingleOrDefaultAsync(x => x.SourceSystem == batch.SourceSystem && x.SourceKey == sourceKey, cancellationToken);
            if (existing is not null)
            {
                if (existing.PayloadHash != hash)
                {
                    throw new InvalidDataException("This source key already exists with a different payload. Assign a new source key to the corrected export so the certified record is never overwritten.");
                }

                batch.Status = BatchStatus.Duplicate;
                batch.GameRecordId = existing.Id;
                AddAudit(request.Operator.Name, "DuplicateImportSkipped", "GameRecord", existing.Id, new { batchId = batch.Id, hash });
                await db.SaveChangesAsync(cancellationToken);
                return new IngestGameResult(batch.Id, existing.Id, true, existing.Exceptions.Count(x => x.Status == ExceptionStatus.Open), existing.Status);
            }

            var game = new GameRecord
            {
                BatchId = batch.Id,
                SourceSystem = batch.SourceSystem,
                SourceKey = sourceKey,
                SourceFileName = batch.SourceFileName,
                PayloadHash = hash,
                Season = request.Season,
                Week = request.Week,
                HomeTeam = homeTeam,
                AwayTeam = awayTeam,
                HomeScore = homeScore,
                AwayScore = awayScore,
                RawJson = request.RawJson,
                ImportedBy = request.Operator.Name
            };

            MapStats(root, game);
            MapPlays(root, game);
            foreach (var finding in reconciliation.Validate(root, homeScore, awayScore))
            {
                game.Exceptions.Add(new RecordException { Code = finding.Code, Severity = finding.Severity, Message = finding.Message });
            }

            game.Status = game.Exceptions.Count == 0 ? GameStatus.ReadyForCertification : GameStatus.NeedsReview;
            batch.Status = BatchStatus.Completed;
            db.GameRecords.Add(game);
            batch.GameRecordId = game.Id;
            AddAudit(request.Operator.Name, "GameImported", "GameRecord", game.Id, new
            {
                batchId = batch.Id,
                sourceKey,
                hash,
                homeTeam,
                awayTeam,
                homeScore,
                awayScore,
                exceptionCount = game.Exceptions.Count
            });
            await db.SaveChangesAsync(cancellationToken);
            return new IngestGameResult(batch.Id, game.Id, false, game.Exceptions.Count, game.Status);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or InvalidOperationException)
        {
            batch.Status = BatchStatus.Failed;
            batch.FailureMessage = exception.Message;
            AddAudit(request.Operator.Name, "IngestionFailed", "IngestionBatch", batch.Id, new { hash, error = exception.Message });
            await db.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    private static (string Team, decimal Score) ReadFinalSide(JsonElement finalScore, string side, string? teamOverride)
    {
        if (!finalScore.TryGetProperty(side, out var value))
        {
            throw new InvalidDataException($"The final_score.{side} property is missing.");
        }

        var team = teamOverride;
        decimal score;
        if (value.ValueKind == JsonValueKind.Object)
        {
            team = FirstNonBlank(team, ViperballJson.String(value, "team"));
            if (!value.TryGetProperty("score", out var scoreElement) || !scoreElement.TryGetDecimal(out score))
            {
                throw new InvalidDataException($"The final_score.{side}.score value is missing or invalid.");
            }
        }
        else if (!value.TryGetDecimal(out score))
        {
            throw new InvalidDataException($"The final_score.{side} score is invalid.");
        }

        if (string.IsNullOrWhiteSpace(team))
        {
            throw new InvalidDataException($"The {side} team name is missing. Supply a team override for legacy numeric final scores.");
        }

        return (team.Trim(), score);
    }

    private static void MapStats(JsonElement root, GameRecord game)
    {
        if (root.TryGetProperty("stats", out var stats) && stats.ValueKind == JsonValueKind.Object)
        {
            MapTeamStats(stats, game, TeamSide.Home, game.HomeTeam);
            MapTeamStats(stats, game, TeamSide.Away, game.AwayTeam);
        }

        if (root.TryGetProperty("player_stats", out var players) && players.ValueKind == JsonValueKind.Object)
        {
            MapPlayerStats(players, game, TeamSide.Home, game.HomeTeam);
            MapPlayerStats(players, game, TeamSide.Away, game.AwayTeam);
        }

        if (root.TryGetProperty("drive_summary", out var drives) && drives.ValueKind == JsonValueKind.Array)
        {
            var sequence = 0;
            foreach (var drive in drives.EnumerateArray())
            {
                game.Drives.Add(new DriveRecord
                {
                    Sequence = ++sequence,
                    TeamSide = ViperballJson.String(drive, "team", "unknown"),
                    Quarter = ViperballJson.Int(drive, "quarter"),
                    StartYardLine = ViperballJson.Int(drive, "start_yard_line"),
                    Plays = ViperballJson.Int(drive, "plays"),
                    Yards = ViperballJson.Decimal(drive, "yards"),
                    Result = ViperballJson.String(drive, "result", "unknown"),
                    IsDeltaDrive = ViperballJson.Bool(drive, "delta_drive"),
                    IsBonusDrive = ViperballJson.Bool(drive, "bonus_drive"),
                    DriveJson = drive.GetRawText()
                });
            }
        }
    }

    private static void MapTeamStats(JsonElement stats, GameRecord game, TeamSide side, string teamName)
    {
        var sideName = side.ToString().ToLowerInvariant();
        if (ViperballJson.Side(stats, sideName, teamName) is not { } source || source.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        game.TeamStats.Add(new TeamGameStat
        {
            Side = side,
            TeamName = teamName,
            TotalYards = ViperballJson.Decimal(source, "total_yards"),
            RushingYards = ViperballJson.Decimal(source, "rushing_yards"),
            KickPassYards = ViperballJson.Decimal(source, "kick_pass_yards"),
            TotalPlays = ViperballJson.Int(source, "total_plays"),
            Touchdowns = ViperballJson.Int(source, "touchdowns"),
            LateralChains = ViperballJson.Int(source, "lateral_chains"),
            SuccessfulLaterals = ViperballJson.Int(source, "successful_laterals"),
            FumblesLost = ViperballJson.Int(source, "fumbles_lost"),
            TurnoversOnDowns = ViperballJson.Int(source, "turnovers_on_downs"),
            DropKicksMade = ViperballJson.Int(source, "drop_kicks_made"),
            DropKicksAttempted = ViperballJson.Int(source, "drop_kicks_attempted"),
            PlaceKicksMade = ViperballJson.Int(source, "place_kicks_made"),
            PlaceKicksAttempted = ViperballJson.Int(source, "place_kicks_attempted"),
            KickPassesAttempted = ViperballJson.Int(source, "kick_passes_attempted"),
            KickPassesCompleted = ViperballJson.Int(source, "kick_passes_completed"),
            KickPassTouchdowns = ViperballJson.Int(source, "kick_pass_tds"),
            Penalties = ViperballJson.Int(source, "penalties"),
            PenaltyYards = ViperballJson.Int(source, "penalty_yards"),
            ViperEfficiency = ViperballJson.Decimal(source, "viper_efficiency"),
            LateralEfficiency = ViperballJson.Decimal(source, "lateral_efficiency"),
            EpaPerPlay = source.TryGetProperty("epa", out var epa) ? ViperballJson.Decimal(epa, "epa_per_play") : 0,
            StatsJson = source.GetRawText()
        });

        if (!source.TryGetProperty("down_conversions", out var conversions) || conversions.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var conversion in conversions.EnumerateObject())
        {
            if (!int.TryParse(conversion.Name, NumberStyles.None, CultureInfo.InvariantCulture, out var down))
            {
                continue;
            }

            game.DownConversions.Add(new DownConversionStat
            {
                Side = side,
                TeamName = teamName,
                Down = down,
                Attempts = ViperballJson.Int(conversion.Value, "attempts"),
                Converted = ViperballJson.Int(conversion.Value, "converted"),
                Rate = ViperballJson.Decimal(conversion.Value, "rate")
            });
        }
    }

    private static void MapPlayerStats(JsonElement players, GameRecord game, TeamSide side, string teamName)
    {
        var sideName = side.ToString().ToLowerInvariant();
        if (ViperballJson.Side(players, sideName, teamName) is not { } source || source.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var player in source.EnumerateArray())
        {
            game.PlayerStats.Add(new PlayerGameStat
            {
                Side = side,
                TeamName = teamName,
                PlayerTag = ViperballJson.String(player, "tag", "unknown"),
                PlayerName = ViperballJson.String(player, "name", "Unknown player"),
                Position = ViperballJson.String(player, "position", "Unspecified"),
                OffensiveSnaps = ViperballJson.Int(player, "offensive_snaps"),
                DefensiveSnaps = ViperballJson.Int(player, "defensive_snaps"),
                Touches = ViperballJson.Int(player, "touches"),
                RushingYards = ViperballJson.Decimal(player, "rushing_yards"),
                RushingTouchdowns = ViperballJson.Int(player, "rushing_tds"),
                TotalTouchdowns = ViperballJson.Int(player, "tds"),
                AllPurposeYards = ViperballJson.Decimal(player, "all_purpose_yards"),
                KickPassesAttempted = ViperballJson.Int(player, "kick_passes_thrown"),
                KickPassesCompleted = ViperballJson.Int(player, "kick_passes_completed"),
                KickPassYards = ViperballJson.Decimal(player, "kick_pass_yards"),
                KickPassTouchdowns = ViperballJson.Int(player, "kick_pass_tds"),
                Tackles = ViperballJson.Int(player, "tackles"),
                WinProbabilityAdded = ViperballJson.Decimal(player, "wpa"),
                StatsJson = player.GetRawText()
            });
        }
    }

    private static void MapPlays(JsonElement root, GameRecord game)
    {
        if (!root.TryGetProperty("play_by_play", out var plays) || plays.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        var previousHome = 0m;
        var previousAway = 0m;
        var sequence = 0;
        foreach (var play in plays.EnumerateArray())
        {
            var home = ViperballJson.NullableDecimal(play, "home_score");
            var away = ViperballJson.NullableDecimal(play, "away_score");
            var homeDelta = home is null ? 0 : home.Value - previousHome;
            var awayDelta = away is null ? 0 : away.Value - previousAway;
            if (home is not null && away is not null)
            {
                previousHome = home.Value;
                previousAway = away.Value;
            }

            game.Plays.Add(new PlayRecord
            {
                PlayNumber = ViperballJson.Int(play, "play_number", ++sequence),
                Quarter = ViperballJson.Int(play, "quarter"),
                TimeRemainingSeconds = ViperballJson.Int(play, "time_remaining"),
                Possession = ViperballJson.String(play, "possession", "unknown"),
                Down = ViperballJson.NullableInt(play, "down"),
                YardsToGo = ViperballJson.NullableInt(play, "yards_to_go"),
                PlayType = ViperballJson.String(play, "play_type", "unknown"),
                PlayFamily = ViperballJson.String(play, "play_family", "unclassified"),
                Yards = ViperballJson.Decimal(play, "yards"),
                Result = ViperballJson.String(play, "result", "unknown"),
                Description = ViperballJson.String(play, "description"),
                HasFumble = ViperballJson.Bool(play, "fumble"),
                HomeScore = home,
                AwayScore = away,
                HomeScoreDelta = homeDelta,
                AwayScoreDelta = awayDelta,
                ExpectedPointsAdded = ViperballJson.NullableDecimal(play, "epa"),
                PlayJson = play.GetRawText()
            });
        }
    }

    private void AddAudit(string actor, string action, string entityType, Guid entityId, object details)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            Actor = actor,
            Action = action,
            EntityType = entityType,
            EntityId = entityId.ToString(),
            DetailsJson = JsonSerializer.Serialize(details)
        });
    }

    private static string? FirstNonBlank(params string?[] values) => values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim();
}
