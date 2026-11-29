namespace IrajeGuard;

public class AuditWorker : BackgroundService
{
    private readonly AuditQueue _queue;

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<AuditWorker> _logger;

    private readonly MonitoringEvents _monitor;

    public AuditWorker(
        AuditQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<AuditWorker> logger,
        MonitoringEvents monitor)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _monitor = monitor;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Audit worker started."
        );

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var message = await _queue.DequeueAsync(
                    stoppingToken
                );

                await SaveAuditAsync(
                    message,
                    stoppingToken
                );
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
                    "Audit processing failed."
                );
            }
        }
    }

    private async Task SaveAuditAsync(
        AuditMessage message,
        CancellationToken stoppingToken)
    {
        // Maximum three attempts
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var scope =
                    _scopeFactory.CreateScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<PamDbContext>();

                var audit = new AuditEvent
                {
                    ActorId = message.ActorId,

                    Action = message.Action,

                    SessionId = message.SessionId,

                    CreatedAt = message.CreatedAt
                };

                db.Audit.Add(audit);

                await db.SaveChangesAsync(
                    stoppingToken
                );

                _logger.LogInformation(
                    "Audit saved: {Action}",
                    message.Action
                );

                await _monitor.AuditChanged();

                return;
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Audit write failed. Attempt {Attempt}",
                    attempt
                );

                if (attempt < 3)
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(attempt),
                        stoppingToken
                    );
                }
                else
                {
                    _logger.LogCritical(
                        "Audit event could not be saved: {Action}",
                        message.Action
                    );
                }
            }
        }
    }
}