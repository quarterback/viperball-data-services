using Microsoft.EntityFrameworkCore;
using Viperball.DataServices.Domain;

namespace Viperball.DataServices.Data;

public sealed class ViperballDbContext(DbContextOptions<ViperballDbContext> options) : DbContext(options)
{
    public DbSet<IngestionBatch> IngestionBatches => Set<IngestionBatch>();
    public DbSet<GameRecord> GameRecords => Set<GameRecord>();
    public DbSet<TeamGameStat> TeamGameStats => Set<TeamGameStat>();
    public DbSet<PlayerGameStat> PlayerGameStats => Set<PlayerGameStat>();
    public DbSet<DriveRecord> DriveRecords => Set<DriveRecord>();
    public DbSet<PlayRecord> PlayRecords => Set<PlayRecord>();
    public DbSet<DownConversionStat> DownConversionStats => Set<DownConversionStat>();
    public DbSet<RecordException> RecordExceptions => Set<RecordException>();
    public DbSet<CertificationRecord> CertificationRecords => Set<CertificationRecord>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IngestionBatch>(entity =>
        {
            entity.Property(x => x.SourceFileName).HasMaxLength(260);
            entity.Property(x => x.SourceSystem).HasMaxLength(80);
            entity.Property(x => x.PayloadHash).HasMaxLength(64);
            entity.Property(x => x.ReceivedBy).HasMaxLength(200);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            entity.HasOne(x => x.GameRecord).WithMany().HasForeignKey(x => x.GameRecordId);
        });

        modelBuilder.Entity<GameRecord>(entity =>
        {
            entity.Ignore(x => x.Batch);
            entity.Property(x => x.SourceSystem).HasMaxLength(80);
            entity.Property(x => x.SourceKey).HasMaxLength(300);
            entity.Property(x => x.SourceFileName).HasMaxLength(260);
            entity.Property(x => x.PayloadHash).HasMaxLength(64);
            entity.Property(x => x.HomeTeam).HasMaxLength(200);
            entity.Property(x => x.AwayTeam).HasMaxLength(200);
            entity.Property(x => x.ImportedBy).HasMaxLength(200);
            entity.Property(x => x.CertifiedBy).HasMaxLength(200);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.RawJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(x => new { x.SourceSystem, x.SourceKey }).IsUnique();
            entity.HasIndex(x => new { x.Season, x.Week });
            entity.HasIndex(x => x.Status);
        });

        modelBuilder.Entity<TeamGameStat>(entity =>
        {
            entity.Property(x => x.TeamName).HasMaxLength(200);
            entity.Property(x => x.Side).HasConversion<string>().HasMaxLength(10);
            entity.Property(x => x.StatsJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(x => new { x.GameRecordId, x.Side }).IsUnique();
            entity.HasIndex(x => x.TeamName);
            entity.HasOne(x => x.GameRecord).WithMany(x => x.TeamStats).HasForeignKey(x => x.GameRecordId);
        });

        modelBuilder.Entity<PlayerGameStat>(entity =>
        {
            entity.Property(x => x.TeamName).HasMaxLength(200);
            entity.Property(x => x.PlayerTag).HasMaxLength(40);
            entity.Property(x => x.PlayerName).HasMaxLength(200);
            entity.Property(x => x.Position).HasMaxLength(100);
            entity.Property(x => x.Side).HasConversion<string>().HasMaxLength(10);
            entity.Property(x => x.StatsJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(x => new { x.TeamName, x.PlayerName });
            entity.HasOne(x => x.GameRecord).WithMany(x => x.PlayerStats).HasForeignKey(x => x.GameRecordId);
        });

        modelBuilder.Entity<DriveRecord>(entity =>
        {
            entity.Property(x => x.TeamSide).HasMaxLength(20);
            entity.Property(x => x.Result).HasMaxLength(100);
            entity.Property(x => x.DriveJson).HasColumnType("nvarchar(max)");
            entity.HasOne(x => x.GameRecord).WithMany(x => x.Drives).HasForeignKey(x => x.GameRecordId);
        });

        modelBuilder.Entity<PlayRecord>(entity =>
        {
            entity.Property(x => x.Possession).HasMaxLength(40);
            entity.Property(x => x.PlayType).HasMaxLength(80);
            entity.Property(x => x.PlayFamily).HasMaxLength(80);
            entity.Property(x => x.Result).HasMaxLength(100);
            entity.Property(x => x.PlayJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(x => new { x.GameRecordId, x.PlayNumber });
            entity.HasIndex(x => new { x.PlayFamily, x.Result });
            entity.HasOne(x => x.GameRecord).WithMany(x => x.Plays).HasForeignKey(x => x.GameRecordId);
        });

        modelBuilder.Entity<DownConversionStat>(entity =>
        {
            entity.Property(x => x.TeamName).HasMaxLength(200);
            entity.Property(x => x.Side).HasConversion<string>().HasMaxLength(10);
            entity.HasOne(x => x.GameRecord).WithMany(x => x.DownConversions).HasForeignKey(x => x.GameRecordId);
        });

        modelBuilder.Entity<RecordException>(entity =>
        {
            entity.Property(x => x.Code).HasMaxLength(80);
            entity.Property(x => x.Severity).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ClosedBy).HasMaxLength(200);
            entity.HasIndex(x => new { x.Status, x.Severity });
            entity.HasOne(x => x.GameRecord).WithMany(x => x.Exceptions).HasForeignKey(x => x.GameRecordId);
        });

        modelBuilder.Entity<CertificationRecord>(entity =>
        {
            entity.Property(x => x.CertifiedBy).HasMaxLength(200);
            entity.Property(x => x.PayloadHash).HasMaxLength(64);
            entity.HasOne(x => x.GameRecord).WithMany(x => x.Certifications).HasForeignKey(x => x.GameRecordId);
        });

        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.Property(x => x.Actor).HasMaxLength(200);
            entity.Property(x => x.Action).HasMaxLength(100);
            entity.Property(x => x.EntityType).HasMaxLength(100);
            entity.Property(x => x.EntityId).HasMaxLength(80);
            entity.Property(x => x.DetailsJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(x => new { x.EntityType, x.EntityId, x.OccurredAt });
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties().Where(x => x.ClrType == typeof(decimal) || x.ClrType == typeof(decimal?)))
            {
                property.SetPrecision(18);
                property.SetScale(4);
            }
        }
    }
}
