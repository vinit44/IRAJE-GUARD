using Microsoft.AspNetCore.SignalR;

namespace IrajeGuard;

public class MonitoringEvents
{
    private readonly IHubContext<MonitoringHub> _hub;

    private readonly ILogger<MonitoringEvents> _logger;

    public MonitoringEvents(
        IHubContext<MonitoringHub> hub,
        ILogger<MonitoringEvents> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task SessionChanged(
        int userId,
        int sessionId,
        string status)
    {
        try
        {
            var data = new
            {
                sessionId,
                status
            };

            await _hub.Clients.Group("admins")
                .SendAsync("Changed", data);

            await _hub.Clients.User(userId.ToString())
                .SendAsync("Changed", data);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex, "Session notification failed."
            );
        }
    }

    public async Task CommandAnalyzed(CommandLog log)
    {
        try
        {
            await _hub.Clients.Group("admins")
                .SendAsync("CommandExecuted", log);

            await _hub.Clients
                .User(log.ActorId.ToString())
                .SendAsync("CommandExecuted", log);

            if (log.Risk >= 70)
            {
                await _hub.Clients.Group("admins")
                    .SendAsync("HighRisk", log);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex, "Command notification failed."
            );
        }
    }

    public async Task AuditChanged()
    {
        try
        {
            await _hub.Clients.Group("admins")
                .SendAsync("AuditUpdated");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex, "Audit notification failed."
            );
        }
    }
}