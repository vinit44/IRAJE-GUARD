using Microsoft.EntityFrameworkCore;

namespace IrajeGuard;

public class SessionExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<SessionExpiryWorker> _logger;

    public SessionExpiryWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<SessionExpiryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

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
                using var scope =
                    _scopeFactory.CreateScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<PamDbContext>();

                var now = DateTime.UtcNow;

                int expiredCount = await db.Sessions
                    .Where(s =>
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

                if (expiredCount > 0)
                {
                    _logger.LogInformation(
                        "{Count} privileged sessions expired.",
                        expiredCount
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
                    "Error while checking expired sessions."
                );
            }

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
    }
}