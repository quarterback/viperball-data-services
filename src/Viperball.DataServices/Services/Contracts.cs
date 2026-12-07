using Viperball.DataServices.Domain;

namespace Viperball.DataServices.Services;

public sealed record Operator(string Name, IReadOnlyCollection<string> Roles)
{
    public static Operator LocalAdmin { get; } = new("local.admin", ["Records.Admin", "Records.Certifier"]);
    public static Operator System { get; } = new("system.seed", ["Records.Admin", "Records.Certifier"]);

    public bool HasRole(string role) => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    public void Require(string role)
    {
        if (!HasRole(role))
        {
            throw new UnauthorizedAccessException($"The {role} role is required for this action.");
        }
    }
}

public sealed record IngestGameRequest(
    string RawJson,
    string SourceFileName,
    string SourceSystem,
    int? Season,
    int? Week,
    string? SourceKey,
    string? HomeTeamOverride,
    string? AwayTeamOverride,
    Operator Operator);

public sealed record IngestGameResult(Guid BatchId, Guid GameId, bool IsDuplicate, int OpenExceptions, GameStatus Status);

public sealed record DashboardSummary(
    int TotalGames,
    int CertifiedGames,
    int GamesNeedingReview,
    int OpenErrors,
    int OpenWarnings,
    IReadOnlyList<GameRecord> RecentGames);

public sealed record ResearchFilter(int? Season, string? Team, bool CertifiedOnly = true);

public sealed record TeamSummaryRow(
    string TeamName,
    int Games,
    int Wins,
    int Losses,
    int Ties,
    decimal PointsFor,
    decimal PointsAgainst,
    decimal AverageTotalYards,
    decimal YardsPerPlay,
    decimal KickPassCompletionPct,
    decimal AverageLateralEfficiency,
    decimal AverageEpaPerPlay,
    int CertifiedGames);

public sealed record SeasonTrendRow(
    string TeamName,
    int Season,
    int Games,
    decimal AveragePointsFor,
    decimal AveragePointsAgainst,
    decimal AverageTotalYards,
    decimal AverageEpaPerPlay);

public sealed record PlayFamilyRow(
    string PlayFamily,
    int Plays,
    decimal TotalYards,
    decimal YardsPerPlay,
    decimal AverageEpa,
    int ExplosivePlays,
    int TurnoverPlays);

public sealed record KickingRow(
    string TeamName,
    int DropKicksAttempted,
    int DropKicksMade,
    decimal DropKickPointsPerAttempt,
    int PlaceKicksAttempted,
    int PlaceKicksMade,
    decimal PlaceKickPointsPerAttempt);

public sealed record DownConversionRow(string TeamName, int Down, int Attempts, int Converted, decimal ConversionPct);
