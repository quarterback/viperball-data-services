namespace Viperball.DataServices.Domain;

public sealed class IngestionBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string SourceFileName { get; set; }
    public required string SourceSystem { get; set; }
    public required string PayloadHash { get; set; }
    public BatchStatus Status { get; set; } = BatchStatus.Processing;
    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;
    public required string ReceivedBy { get; set; }
    public string? FailureMessage { get; set; }
    public Guid? GameRecordId { get; set; }
    public GameRecord? GameRecord { get; set; }
}

public sealed class GameRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BatchId { get; set; }
    public required string SourceSystem { get; set; }
    public required string SourceKey { get; set; }
    public required string SourceFileName { get; set; }
    public required string PayloadHash { get; set; }
    public int? Season { get; set; }
    public int? Week { get; set; }
    public required string HomeTeam { get; set; }
    public required string AwayTeam { get; set; }
    public decimal HomeScore { get; set; }
    public decimal AwayScore { get; set; }
    public GameStatus Status { get; set; } = GameStatus.NeedsReview;
    public required string RawJson { get; set; }
    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;
    public required string ImportedBy { get; set; }
    public DateTimeOffset? CertifiedAt { get; set; }
    public string? CertifiedBy { get; set; }
    public IngestionBatch? Batch { get; set; }
    public List<TeamGameStat> TeamStats { get; set; } = [];
    public List<PlayerGameStat> PlayerStats { get; set; } = [];
    public List<DriveRecord> Drives { get; set; } = [];
    public List<PlayRecord> Plays { get; set; } = [];
    public List<DownConversionStat> DownConversions { get; set; } = [];
    public List<RecordException> Exceptions { get; set; } = [];
    public List<CertificationRecord> Certifications { get; set; } = [];
}

public sealed class TeamGameStat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameRecordId { get; set; }
    public GameRecord? GameRecord { get; set; }
    public TeamSide Side { get; set; }
    public required string TeamName { get; set; }
    public decimal TotalYards { get; set; }
    public decimal RushingYards { get; set; }
    public decimal KickPassYards { get; set; }
    public int TotalPlays { get; set; }
    public int Touchdowns { get; set; }
    public int LateralChains { get; set; }
    public int SuccessfulLaterals { get; set; }
    public int FumblesLost { get; set; }
    public int TurnoversOnDowns { get; set; }
    public int DropKicksMade { get; set; }
    public int DropKicksAttempted { get; set; }
    public int PlaceKicksMade { get; set; }
    public int PlaceKicksAttempted { get; set; }
    public int KickPassesAttempted { get; set; }
    public int KickPassesCompleted { get; set; }
    public int KickPassTouchdowns { get; set; }
    public int Penalties { get; set; }
    public int PenaltyYards { get; set; }
    public decimal ViperEfficiency { get; set; }
    public decimal LateralEfficiency { get; set; }
    public decimal EpaPerPlay { get; set; }
    public required string StatsJson { get; set; }
}

public sealed class PlayerGameStat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameRecordId { get; set; }
    public GameRecord? GameRecord { get; set; }
    public TeamSide Side { get; set; }
    public required string TeamName { get; set; }
    public required string PlayerTag { get; set; }
    public required string PlayerName { get; set; }
    public required string Position { get; set; }
    public int OffensiveSnaps { get; set; }
    public int DefensiveSnaps { get; set; }
    public int Touches { get; set; }
    public decimal RushingYards { get; set; }
    public int RushingTouchdowns { get; set; }
    public int TotalTouchdowns { get; set; }
    public decimal AllPurposeYards { get; set; }
    public int KickPassesAttempted { get; set; }
    public int KickPassesCompleted { get; set; }
    public decimal KickPassYards { get; set; }
    public int KickPassTouchdowns { get; set; }
    public int Tackles { get; set; }
    public decimal WinProbabilityAdded { get; set; }
    public required string StatsJson { get; set; }
}

public sealed class DriveRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameRecordId { get; set; }
    public GameRecord? GameRecord { get; set; }
    public int Sequence { get; set; }
    public required string TeamSide { get; set; }
    public int Quarter { get; set; }
    public int StartYardLine { get; set; }
    public int Plays { get; set; }
    public decimal Yards { get; set; }
    public required string Result { get; set; }
    public bool IsDeltaDrive { get; set; }
    public bool IsBonusDrive { get; set; }
    public required string DriveJson { get; set; }
}

public sealed class PlayRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameRecordId { get; set; }
    public GameRecord? GameRecord { get; set; }
    public int PlayNumber { get; set; }
    public int Quarter { get; set; }
    public int TimeRemainingSeconds { get; set; }
    public required string Possession { get; set; }
    public int? Down { get; set; }
    public int? YardsToGo { get; set; }
    public required string PlayType { get; set; }
    public required string PlayFamily { get; set; }
    public decimal Yards { get; set; }
    public required string Result { get; set; }
    public required string Description { get; set; }
    public bool HasFumble { get; set; }
    public decimal? HomeScore { get; set; }
    public decimal? AwayScore { get; set; }
    public decimal HomeScoreDelta { get; set; }
    public decimal AwayScoreDelta { get; set; }
    public decimal? ExpectedPointsAdded { get; set; }
    public required string PlayJson { get; set; }
}

public sealed class DownConversionStat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameRecordId { get; set; }
    public GameRecord? GameRecord { get; set; }
    public TeamSide Side { get; set; }
    public required string TeamName { get; set; }
    public int Down { get; set; }
    public int Attempts { get; set; }
    public int Converted { get; set; }
    public decimal Rate { get; set; }
}

public sealed class RecordException
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameRecordId { get; set; }
    public GameRecord? GameRecord { get; set; }
    public required string Code { get; set; }
    public ExceptionSeverity Severity { get; set; }
    public required string Message { get; set; }
    public ExceptionStatus Status { get; set; } = ExceptionStatus.Open;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
    public string? ResolutionNote { get; set; }
}

public sealed class CertificationRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GameRecordId { get; set; }
    public GameRecord? GameRecord { get; set; }
    public DateTimeOffset CertifiedAt { get; set; } = DateTimeOffset.UtcNow;
    public required string CertifiedBy { get; set; }
    public required string Note { get; set; }
    public required string PayloadHash { get; set; }
}

public sealed class AuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public required string Actor { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public required string EntityId { get; set; }
    public required string DetailsJson { get; set; }
}
