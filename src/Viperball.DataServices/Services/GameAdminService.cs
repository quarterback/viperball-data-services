using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Viperball.DataServices.Data;
using Viperball.DataServices.Domain;

namespace Viperball.DataServices.Services;

public sealed record GameDetailView(GameRecord Game, IReadOnlyList<AuditEvent> AuditEvents);

public sealed class GameAdminService(ViperballDbContext db)
{
    public async Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var recent = await db.GameRecords.AsNoTracking().OrderByDescending(x => x.ImportedAt).Take(7).ToListAsync(cancellationToken);
        return new DashboardSummary(
            await db.GameRecords.CountAsync(cancellationToken),
            await db.GameRecords.CountAsync(x => x.Status == GameStatus.Certified, cancellationToken),
            await db.GameRecords.CountAsync(x => x.Status == GameStatus.NeedsReview, cancellationToken),
            await db.RecordExceptions.CountAsync(x => x.Status == ExceptionStatus.Open && x.Severity == ExceptionSeverity.Error, cancellationToken),
            await db.RecordExceptions.CountAsync(x => x.Status == ExceptionStatus.Open && x.Severity == ExceptionSeverity.Warning, cancellationToken),
            recent);
    }

    public async Task<IReadOnlyList<GameRecord>> GetRecordsAsync(string? search, int? season, GameStatus? status, CancellationToken cancellationToken = default)
    {
        var query = db.GameRecords.AsNoTracking().Include(x => x.Exceptions).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.HomeTeam.Contains(term) || x.AwayTeam.Contains(term) || x.SourceKey.Contains(term));
        }
        if (season is not null)
        {
            query = query.Where(x => x.Season == season);
        }
        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }
        return await query.OrderByDescending(x => x.Season).ThenByDescending(x => x.Week).ThenByDescending(x => x.ImportedAt).ToListAsync(cancellationToken);
    }

    public async Task<GameDetailView?> GetGameAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var game = await db.GameRecords.AsNoTracking()
            .Include(x => x.TeamStats)
            .Include(x => x.PlayerStats)
            .Include(x => x.Drives)
            .Include(x => x.Plays)
            .Include(x => x.DownConversions)
            .Include(x => x.Exceptions)
            .Include(x => x.Certifications)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (game is null)
        {
            return null;
        }

        var audit = await db.AuditEvents.AsNoTracking()
            .Where(x => x.EntityType == "GameRecord" && x.EntityId == id.ToString())
            .OrderByDescending(x => x.OccurredAt)
            .ToListAsync(cancellationToken);
        return new GameDetailView(game, audit);
    }

    public async Task<IReadOnlyList<RecordException>> GetExceptionsAsync(bool openOnly, CancellationToken cancellationToken = default)
    {
        var query = db.RecordExceptions.AsNoTracking().Include(x => x.GameRecord).AsQueryable();
        if (openOnly)
        {
            query = query.Where(x => x.Status == ExceptionStatus.Open);
        }
        return await query.OrderBy(x => x.Status).ThenByDescending(x => x.Severity).ThenByDescending(x => x.CreatedAt).ToListAsync(cancellationToken);
    }

    public async Task CloseExceptionAsync(Guid exceptionId, bool waive, string note, Operator operatorUser, CancellationToken cancellationToken = default)
    {
        operatorUser.Require("Records.Admin");
        if (string.IsNullOrWhiteSpace(note))
        {
            throw new InvalidDataException("A resolution note is required.");
        }

        var exception = await db.RecordExceptions.Include(x => x.GameRecord).ThenInclude(x => x!.Exceptions)
            .SingleOrDefaultAsync(x => x.Id == exceptionId, cancellationToken) ?? throw new InvalidDataException("The exception no longer exists.");
        if (exception.Status != ExceptionStatus.Open)
        {
            return;
        }

        exception.Status = waive ? ExceptionStatus.Waived : ExceptionStatus.Resolved;
        exception.ClosedAt = DateTimeOffset.UtcNow;
        exception.ClosedBy = operatorUser.Name;
        exception.ResolutionNote = note.Trim();
        var game = exception.GameRecord!;
        if (game.Status != GameStatus.Certified)
        {
            game.Status = game.Exceptions.Any(x => x.Status == ExceptionStatus.Open)
                ? GameStatus.NeedsReview
                : GameStatus.ReadyForCertification;
        }
        AddAudit(operatorUser.Name, waive ? "ExceptionWaived" : "ExceptionResolved", game.Id, new { exceptionId, exception.Code, note = note.Trim() });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task CertifyAsync(Guid gameId, string note, Operator operatorUser, CancellationToken cancellationToken = default)
    {
        operatorUser.Require("Records.Certifier");
        var game = await db.GameRecords.Include(x => x.Exceptions).SingleOrDefaultAsync(x => x.Id == gameId, cancellationToken)
            ?? throw new InvalidDataException("The game record no longer exists.");
        if (game.Status == GameStatus.Certified)
        {
            return;
        }
        if (game.Exceptions.Any(x => x.Status == ExceptionStatus.Open && x.Severity == ExceptionSeverity.Error))
        {
            throw new InvalidDataException("Open error exceptions block certification. Resolve or explicitly waive each error first.");
        }
        if (game.Exceptions.Any(x => x.Status == ExceptionStatus.Open) && string.IsNullOrWhiteSpace(note))
        {
            throw new InvalidDataException("A certification note is required when warning exceptions remain open.");
        }

        game.Status = GameStatus.Certified;
        game.CertifiedAt = DateTimeOffset.UtcNow;
        game.CertifiedBy = operatorUser.Name;
        db.CertificationRecords.Add(new CertificationRecord
        {
            GameRecordId = game.Id,
            CertifiedBy = operatorUser.Name,
            Note = string.IsNullOrWhiteSpace(note) ? "Validated and certified." : note.Trim(),
            PayloadHash = game.PayloadHash
        });
        AddAudit(operatorUser.Name, "GameCertified", game.Id, new { note = note.Trim(), hash = game.PayloadHash });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> GetRawJsonAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.GameRecords.AsNoTracking().Where(x => x.Id == id).Select(x => x.RawJson).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<int>> GetSeasonsAsync(CancellationToken cancellationToken = default) =>
        await db.GameRecords.AsNoTracking().Where(x => x.Season != null).Select(x => x.Season!.Value).Distinct().OrderByDescending(x => x).ToListAsync(cancellationToken);

    private void AddAudit(string actor, string action, Guid gameId, object details)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            Actor = actor,
            Action = action,
            EntityType = "GameRecord",
            EntityId = gameId.ToString(),
            DetailsJson = JsonSerializer.Serialize(details)
        });
    }
}
