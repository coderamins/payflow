using Microsoft.EntityFrameworkCore;
using Npgsql;
using PayFlow.Application.Idempotency;

namespace PayFlow.Infrastructure.Persistence;

public sealed class EfIdempotencyStore(PayFlowDbContext db) : IIdempotencyStore
{
    public async Task<BeginResult> BeginAsync(string key, string requestHash, CancellationToken ct)
    {
        db.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Key = key,
            RequestHash = requestHash,
            CreatedAtUtc = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(ct);
            return new BeginResult(BeginOutcome.Started);
        }
        // 23505 = unique_violation: another request already owns this key
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            db.ChangeTracker.Clear();
            var existing = await db.IdempotencyRecords.AsNoTracking().SingleAsync(x => x.Key == key, ct);

            if (existing.RequestHash != requestHash)

                return new BeginResult(BeginOutcome.HashMismatch);

            return existing.Completed
                ? new BeginResult(BeginOutcome.Replay, new StoredResponse(existing.StatusCode, existing.ResponseBody ?? ""))
                : new BeginResult(BeginOutcome.InProgress);
        }
    }

    public Task CompleteAsync(string key, int statusCode, string body, CancellationToken ct) =>
        db.IdempotencyRecords.Where(x => x.Key == key)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Completed, true)
                .SetProperty(x => x.StatusCode, statusCode)
                .SetProperty(x => x.ResponseBody, body), ct);

    public Task AbandonAsync(string key, CancellationToken ct) =>
        db.IdempotencyRecords.Where(x => x.Key == key).ExecuteDeleteAsync(ct);
}