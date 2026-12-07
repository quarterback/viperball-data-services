using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Viperball.DataServices.Data;
using Viperball.DataServices.Domain;

namespace Viperball.DataServices.Services;

public sealed class ResearchService(ViperballDbContext db)
{
    public async Task<IReadOnlyList<TeamSummaryRow>> GetTeamSummaryAsync(ResearchFilter filter, CancellationToken cancellationToken = default)
    {
        var stats = await TeamStatsQuery(filter).ToListAsync(cancellationToken);
        return stats.GroupBy(x => x.TeamName).Select(group =>
        {
            var rows = group.ToList();
            var attempts = rows.Sum(x => x.KickPassesAttempted);
            var plays = rows.Sum(x => x.TotalPlays);
            return new TeamSummaryRow(
                group.Key,
                rows.Count,
                rows.Count(x => PointsFor(x) > PointsAgainst(x)),
                rows.Count(x => PointsFor(x) < PointsAgainst(x)),
                rows.Count(x => PointsFor(x) == PointsAgainst(x)),
                rows.Sum(PointsFor),
                rows.Sum(PointsAgainst),
                rows.Average(x => x.TotalYards),
                plays == 0 ? 0 : rows.Sum(x => x.TotalYards) / plays,
                attempts == 0 ? 0 : 100m * rows.Sum(x => x.KickPassesCompleted) / attempts,
                rows.Average(x => x.LateralEfficiency),
                rows.Average(x => x.EpaPerPlay),
                rows.Count(x => x.GameRecord!.Status == GameStatus.Certified));
        }).OrderByDescending(x => x.Wins).ThenBy(x => x.TeamName).ToList();
    }

    public async Task<IReadOnlyList<SeasonTrendRow>> GetSeasonTrendsAsync(ResearchFilter filter, CancellationToken cancellationToken = default)
    {
        var stats = await TeamStatsQuery(filter).ToListAsync(cancellationToken);
        return stats.Where(x => x.GameRecord!.Season is not null).GroupBy(x => new { x.TeamName, Season = x.GameRecord!.Season!.Value })
            .Select(group => new SeasonTrendRow(
                group.Key.TeamName,
                group.Key.Season,
                group.Count(),
                group.Average(PointsFor),
                group.Average(PointsAgainst),
                group.Average(x => x.TotalYards),
                group.Average(x => x.EpaPerPlay)))
            .OrderBy(x => x.TeamName).ThenBy(x => x.Season).ToList();
    }

    public async Task<IReadOnlyList<PlayFamilyRow>> GetPlayFamiliesAsync(ResearchFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.PlayRecords.AsNoTracking().Include(x => x.GameRecord).AsQueryable();
        if (filter.CertifiedOnly)
        {
            query = query.Where(x => x.GameRecord!.Status == GameStatus.Certified);
        }
        if (filter.Season is not null)
        {
            query = query.Where(x => x.GameRecord!.Season == filter.Season);
        }
        if (!string.IsNullOrWhiteSpace(filter.Team))
        {
            query = query.Where(x => x.Possession == "home" ? x.GameRecord!.HomeTeam == filter.Team : x.GameRecord!.AwayTeam == filter.Team);
        }
        var plays = await query.ToListAsync(cancellationToken);
        return plays.GroupBy(x => x.PlayFamily).Select(group => new PlayFamilyRow(
            group.Key,
            group.Count(),
            group.Sum(x => x.Yards),
            group.Average(x => x.Yards),
            group.Average(x => x.ExpectedPointsAdded ?? 0),
            group.Count(x => x.Yards >= 20),
            group.Count(x => x.Result.Contains("intercepted", StringComparison.OrdinalIgnoreCase) || x.Result.Contains("turnover", StringComparison.OrdinalIgnoreCase))))
            .OrderByDescending(x => x.Plays).ThenBy(x => x.PlayFamily).ToList();
    }

    public async Task<IReadOnlyList<KickingRow>> GetKickingAsync(ResearchFilter filter, CancellationToken cancellationToken = default)
    {
        var stats = await TeamStatsQuery(filter).ToListAsync(cancellationToken);
        return stats.GroupBy(x => x.TeamName).Select(group =>
        {
            var dropAttempts = group.Sum(x => x.DropKicksAttempted);
            var placeAttempts = group.Sum(x => x.PlaceKicksAttempted);
            return new KickingRow(
                group.Key,
                dropAttempts,
                group.Sum(x => x.DropKicksMade),
                dropAttempts == 0 ? 0 : 5m * group.Sum(x => x.DropKicksMade) / dropAttempts,
                placeAttempts,
                group.Sum(x => x.PlaceKicksMade),
                placeAttempts == 0 ? 0 : 3m * group.Sum(x => x.PlaceKicksMade) / placeAttempts);
        }).OrderBy(x => x.TeamName).ToList();
    }

    public async Task<IReadOnlyList<DownConversionRow>> GetDownConversionsAsync(ResearchFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.DownConversionStats.AsNoTracking().Include(x => x.GameRecord).AsQueryable();
        if (filter.CertifiedOnly)
        {
            query = query.Where(x => x.GameRecord!.Status == GameStatus.Certified);
        }
        if (filter.Season is not null)
        {
            query = query.Where(x => x.GameRecord!.Season == filter.Season);
        }
        if (!string.IsNullOrWhiteSpace(filter.Team))
        {
            query = query.Where(x => x.TeamName == filter.Team);
        }
        var rows = await query.ToListAsync(cancellationToken);
        return rows.GroupBy(x => new { x.TeamName, x.Down }).Select(group =>
        {
            var attempts = group.Sum(x => x.Attempts);
            var converted = group.Sum(x => x.Converted);
            return new DownConversionRow(group.Key.TeamName, group.Key.Down, attempts, converted, attempts == 0 ? 0 : 100m * converted / attempts);
        }).OrderBy(x => x.TeamName).ThenBy(x => x.Down).ToList();
    }

    public async Task<IReadOnlyList<string>> GetTeamsAsync(CancellationToken cancellationToken = default) =>
        await db.TeamGameStats.AsNoTracking().Select(x => x.TeamName).Distinct().OrderBy(x => x).ToListAsync(cancellationToken);

    public async Task<string> ExportTeamSummaryCsvAsync(ResearchFilter filter, CancellationToken cancellationToken = default)
    {
        var rows = await GetTeamSummaryAsync(filter, cancellationToken);
        var csv = new StringBuilder("Team,Games,Wins,Losses,Ties,Points For,Points Against,Avg Total Yards,Yards Per Play,Kick Pass Completion Pct,Avg Lateral Efficiency,Avg EPA Per Play,Certified Games\n");
        foreach (var row in rows)
        {
            csv.AppendLine(string.Join(',', Csv(row.TeamName), row.Games, row.Wins, row.Losses, row.Ties,
                Num(row.PointsFor), Num(row.PointsAgainst), Num(row.AverageTotalYards), Num(row.YardsPerPlay),
                Num(row.KickPassCompletionPct), Num(row.AverageLateralEfficiency), Num(row.AverageEpaPerPlay), row.CertifiedGames));
        }
        return csv.ToString();
    }

    private IQueryable<TeamGameStat> TeamStatsQuery(ResearchFilter filter)
    {
        var query = db.TeamGameStats.AsNoTracking().Include(x => x.GameRecord).AsQueryable();
        if (filter.CertifiedOnly)
        {
            query = query.Where(x => x.GameRecord!.Status == GameStatus.Certified);
        }
        if (filter.Season is not null)
        {
            query = query.Where(x => x.GameRecord!.Season == filter.Season);
        }
        if (!string.IsNullOrWhiteSpace(filter.Team))
        {
            query = query.Where(x => x.TeamName == filter.Team);
        }
        return query;
    }

    private static decimal PointsFor(TeamGameStat stat) => stat.Side == TeamSide.Home ? stat.GameRecord!.HomeScore : stat.GameRecord!.AwayScore;
    private static decimal PointsAgainst(TeamGameStat stat) => stat.Side == TeamSide.Home ? stat.GameRecord!.AwayScore : stat.GameRecord!.HomeScore;
    private static string Num(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);
    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}
