namespace PayFlow.Application.Idempotency;

public enum BeginOutcome { Started, Replay, InProgress, HashMismatch }

public sealed record StoredResponse(int StatusCode, string Body);
public sealed record BeginResult(BeginOutcome Outcome, StoredResponse? Response = null);

public interface IIdempotencyStore
{
    Task<BeginResult> BeginAsync(string key, string requestHash, CancellationToken ct);
    Task CompleteAsync(string key, int statusCode, string body, CancellationToken ct);
    Task AbandonAsync(string key, CancellationToken ct);
}