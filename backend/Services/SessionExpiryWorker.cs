using Microsoft.EntityFrameworkCore;

namespace IrajeGuard;

public class SessionExpiryWorker : BackgroundService
{
    // Dependency injection services
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<SessionExpiryWorker> _logger;

    private readonly AuditQueue _auditQueue;

    private readonly MonitoringEvents _monitor;

    // Constructor
    public SessionExpiryWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<SessionExpiryWorker> logger,
        AuditQueue auditQueue,
        MonitoringEvents monitor)
    {
        _scopeFactory = scopeFactory;

        _logger = logger;

        _auditQueue = auditQueue;

        _monitor = monitor;
    }

    // Background worker execution
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Session expiry worker started."
        );

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Create database dependency scope
                using var scope =
                    _scopeFactory.CreateScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<PamDbContext>();

                var now = DateTime.UtcNow;

                // Find all expired active sessions
                var expiredSessions = await db.Sessions
                    .AsNoTracking()
                    .Where(s =>
                        s.Status == "Active" &&
                        s.ExpiresAt <= now
                    )
                    .ToListAsync(stoppingToken);

                // Process each expired session
                foreach (var session in expiredSessions)
                {
                    // Atomically update session status
                    int updated = await db.Sessions
                        .Where(s =>
                            s.Id == session.Id &&
                            s.Status == "Active" &&
                            s.ExpiresAt <= now
                        )
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                s => s.Status,
                                "Expired"
                            ),
                            stoppingToken
                        );

                    // Ignore already processed sessions
                    if (updated == 0)
                    {
                        continue;
                    }

                    // Add automated audit event
                    // ActorId 0 represents system activity
                    _auditQueue.Enqueue(
                        0,
                        "SESSION_EXPIRED",
                        session.Id
                    );

                    // Notify administrator and session owner
                    await _monitor.SessionChanged(
                        session.UserId,
                        session.Id,
                        "Expired"
                    );

                    _logger.LogInformation(
                        "Session {Id} expired.",
                        session.Id
                    );
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Session expiry processing failed."
                );
            }

            // Check for expired sessions every 5 seconds
            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(5),
                    stoppingToken
                );
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation(
            "Session expiry worker stopped."
        );
    }
}