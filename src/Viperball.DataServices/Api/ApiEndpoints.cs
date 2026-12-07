using System.Text;
using Microsoft.EntityFrameworkCore;
using Viperball.DataServices.Data;
using Viperball.DataServices.Services;

namespace Viperball.DataServices.Api;

public sealed record CloseExceptionRequest(bool Waive, string Note);
public sealed record CertificationRequest(string Note);

public static class ApiEndpoints
{
    public static void MapApiEndpoints(this WebApplication app, bool entraEnabled)
    {
        var api = app.MapGroup("/api");
        var ingest = api.MapPost("/ingestion/games", async (HttpRequest request, GameIngestionService ingestion) =>
        {
            try
            {
                var raw = await ReadBodyAsync(request);
                var result = await ingestion.IngestAsync(new IngestGameRequest(
                    raw,
                    Header(request, "X-File-Name", "viperball-game.json"),
                    Header(request, "X-Source-System", "Viperball"),
                    NullableIntHeader(request, "X-Season"),
                    NullableIntHeader(request, "X-Week"),
                    OptionalHeader(request, "X-Source-Key"),
                    OptionalHeader(request, "X-Home-Team"),
                    OptionalHeader(request, "X-Away-Team"),
                    OperatorContext.FromClaims(request.HttpContext.User, entraEnabled)));
                return result.IsDuplicate ? Results.Ok(result) : Results.Created($"/api/games/{result.GameId}", result);
            }
            catch (Exception exception) when (exception is InvalidDataException or InvalidOperationException)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });
        if (entraEnabled) ingest.RequireAuthorization();

        api.MapGet("/games", async (string? search, int? season, GameAdminService admin) =>
        {
            var games = await admin.GetRecordsAsync(search, season, null);
            return Results.Ok(games.Select(GameSummary));
        });

        api.MapGet("/games/{id:guid}", async (Guid id, GameAdminService admin) =>
        {
            var detail = await admin.GetGameAsync(id);
            if (detail is null) return Results.NotFound();
            var game = detail.Game;
            return Results.Ok(new
            {
                id = game.Id,
                sourceSystem = game.SourceSystem,
                sourceKey = game.SourceKey,
                sourceFileName = game.SourceFileName,
                payloadHash = game.PayloadHash,
                season = game.Season,
                week = game.Week,
                homeTeam = game.HomeTeam,
                awayTeam = game.AwayTeam,
                homeScore = game.HomeScore,
                awayScore = game.AwayScore,
                status = game.Status.ToString(),
                importedAt = game.ImportedAt,
                importedBy = game.ImportedBy,
                certifiedAt = game.CertifiedAt,
                certifiedBy = game.CertifiedBy,
                teamStats = game.TeamStats.Select(x => new { x.Side, x.TeamName, x.TotalYards, x.TotalPlays, x.Touchdowns, x.KickPassesAttempted, x.KickPassesCompleted, x.KickPassYards, x.DropKicksMade, x.PlaceKicksMade, x.EpaPerPlay }),
                playerStats = game.PlayerStats.Select(x => new { x.Side, x.TeamName, x.PlayerTag, x.PlayerName, x.Position, x.Touches, x.RushingYards, x.TotalTouchdowns, x.AllPurposeYards, x.WinProbabilityAdded }),
                exceptions = game.Exceptions.Select(x => new { x.Id, x.Code, severity = x.Severity.ToString(), status = x.Status.ToString(), x.Message, x.ResolutionNote }),
                audit = detail.AuditEvents.Select(x => new { x.OccurredAt, x.Actor, x.Action, x.DetailsJson })
            });
        });

        api.MapGet("/games/{id:guid}/export", async (Guid id, GameAdminService admin) =>
        {
            var raw = await admin.GetRawJsonAsync(id);
            return raw is null ? Results.NotFound() : Results.File(Encoding.UTF8.GetBytes(raw), "application/json", $"viperball-{id}.json");
        });

        var closeException = api.MapPost("/exceptions/{id:guid}/close", async (Guid id, CloseExceptionRequest body, HttpContext context, GameAdminService admin) =>
        {
            try
            {
                await admin.CloseExceptionAsync(id, body.Waive, body.Note, OperatorContext.FromClaims(context.User, entraEnabled));
                return Results.NoContent();
            }
            catch (InvalidDataException exception) { return Results.BadRequest(new { error = exception.Message }); }
        });
        if (entraEnabled) closeException.RequireAuthorization();

        var certify = api.MapPost("/games/{id:guid}/certify", async (Guid id, CertificationRequest body, HttpContext context, GameAdminService admin) =>
        {
            try
            {
                await admin.CertifyAsync(id, body.Note, OperatorContext.FromClaims(context.User, entraEnabled));
                return Results.NoContent();
            }
            catch (InvalidDataException exception) { return Results.BadRequest(new { error = exception.Message }); }
        });
        if (entraEnabled) certify.RequireAuthorization();

        api.MapGet("/research/team-summary", async (int? season, string? team, bool certifiedOnly, ResearchService research) =>
            Results.Ok(await research.GetTeamSummaryAsync(new ResearchFilter(season, team, certifiedOnly))));
        api.MapGet("/research/season-trends", async (int? season, string? team, bool certifiedOnly, ResearchService research) =>
            Results.Ok(await research.GetSeasonTrendsAsync(new ResearchFilter(season, team, certifiedOnly))));
        api.MapGet("/research/play-families", async (int? season, string? team, bool certifiedOnly, ResearchService research) =>
            Results.Ok(await research.GetPlayFamiliesAsync(new ResearchFilter(season, team, certifiedOnly))));
        api.MapGet("/research/export", async (int? season, string? team, bool certifiedOnly, ResearchService research) =>
            Results.File(Encoding.UTF8.GetBytes(await research.ExportTeamSummaryCsvAsync(new ResearchFilter(season, team, certifiedOnly))), "text/csv", "viperball-team-summary.csv"));
    }

    private static object GameSummary(Domain.GameRecord game) => new
    {
        game.Id,
        game.SourceKey,
        game.Season,
        game.Week,
        game.HomeTeam,
        game.AwayTeam,
        game.HomeScore,
        game.AwayScore,
        status = game.Status.ToString(),
        game.ImportedAt,
        openExceptions = game.Exceptions.Count(x => x.Status == Domain.ExceptionStatus.Open)
    };

    private static async Task<string> ReadBodyAsync(HttpRequest request)
    {
        if (request.ContentLength > GameIngestionService.MaximumPayloadBytes) throw new InvalidDataException("The request exceeds the 10 MB limit.");
        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        var raw = await reader.ReadToEndAsync();
        if (Encoding.UTF8.GetByteCount(raw) > GameIngestionService.MaximumPayloadBytes) throw new InvalidDataException("The request exceeds the 10 MB limit.");
        return raw;
    }

    private static string Header(HttpRequest request, string name, string fallback) => OptionalHeader(request, name) ?? fallback;
    private static string? OptionalHeader(HttpRequest request, string name) => request.Headers.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.ToString() : null;
    private static int? NullableIntHeader(HttpRequest request, string name) => int.TryParse(OptionalHeader(request, name), out var value) ? value : null;
}
