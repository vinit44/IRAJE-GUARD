using System.Collections.Concurrent;

namespace IrajeGuard;

public record AuditMessage(
    int ActorId,
    string Action,
    int SessionId,
    DateTime CreatedAt
);

public class AuditQueue
{
    private readonly ConcurrentQueue<AuditMessage>
        _queue = new();

    private readonly SemaphoreSlim
        _signal = new(0);

    // Producer adds an event to the queue
    public void Enqueue(
        int actorId,
        string action,
        int sessionId = 0)
    {
        var message = new AuditMessage(
            actorId,
            action,
            sessionId,
            DateTime.UtcNow
        );

        _queue.Enqueue(message);

        _signal.Release();
    }

    // Consumer waits for available events
    public async Task<AuditMessage> DequeueAsync(
        CancellationToken cancellationToken)
    {
        await _signal.WaitAsync(
            cancellationToken
        );

        if (_queue.TryDequeue(out var message))
        {
            return message;
        }

        throw new InvalidOperationException(
            "Audit queue is empty."
        );
    }
}