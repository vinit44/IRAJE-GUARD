using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IrajeGuard;

public static class CommandEndpoints
{
    public static void MapCommandEndpoints(
        this WebApplication app)
    {
        // =========================================
        // 1. SUBMIT AND ANALYZE COMMAND
        // =========================================

        app.MapPost(
            "/api/sessions/{id:int}/commands",
            async (
                int id,
                CommandRequest request,
                PamDbContext db,
                ClaimsPrincipal user,
                AuditQueue auditQueue,
                MonitoringEvents monitor) =>
        {
            // Validate command input
            if (string.IsNullOrWhiteSpace(request.Command)
                || request.Command.Length > 2000)
            {
                return Results.BadRequest(new
                {
                    message =
                        "Command must contain 1 to 2000 characters."
                });
            }

            // Get authenticated user ID
            int userId = int.Parse(
                user.FindFirstValue(
                    ClaimTypes.NameIdentifier
                )!
            );

            // Find privileged session
            var session = await db.Sessions
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.Id == id
                );

            if (session == null)
            {
                return Results.NotFound(new
                {
                    message = "Session not found."
                });
            }

            // Only session owner can submit commands
            if (session.UserId != userId)
            {
                return Results.Forbid();
            }

            var now = DateTime.UtcNow;

            // Validate status and expiry
            if (session.Status != "Active"
                || session.ExpiresAt <= now)
            {
                return Results.Conflict(new
                {
                    message =
                        "Session is expired or terminated."
                });
            }

            // Analyze simulated command
            var risk = RiskEngine.Analyze(
                request.Command,
                now
            );

            // Start database transaction
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            // Recheck expiry immediately before update
            var updateTime = DateTime.UtcNow;

            // Atomically validate and update risk
            int updated = await db.Sessions
                .Where(s =>
                    s.Id == id &&
                    s.UserId == userId &&
                    s.Status == "Active" &&
                    s.ExpiresAt > updateTime
                )
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        s => s.Risk,

                        s => s.Risk > risk.Score
                            ? s.Risk
                            : risk.Score
                    )
                );

            // Reject inactive sessions
            if (updated == 0)
            {
                await transaction.RollbackAsync();

                return Results.Conflict(new
                {
                    message =
                        "Session is no longer active."
                });
            }

            // Create command history
            var commandLog = new CommandLog
            {
                SessionId = id,

                ActorId = userId,

                Command = request.Command.Trim(),

                Risk = risk.Score,

                Explanation = risk.Explanation,

                CreatedAt = now
            };

            // Save command to MySQL
            db.Commands.Add(commandLog);

            await db.SaveChangesAsync();

            // Commit business transaction
            await transaction.CommitAsync();

            // Queue command audit event
            auditQueue.Enqueue(
                userId,
                "COMMAND_ANALYZED",
                id
            );

            // Queue high-risk audit event
            if (risk.Score >= 70)
            {
                auditQueue.Enqueue(
                    userId,
                    "HIGH_RISK_DETECTED",
                    id
                );
            }

            // Send live command and risk notifications
            await monitor.CommandAnalyzed(
                commandLog
            );

            // Return explainable analysis
            return Results.Ok(new
            {
                message =
                    "Command analyzed successfully.",

                simulated = true,

                commandId = commandLog.Id,

                sessionId = id,

                command = commandLog.Command,

                risk = risk.Score,

                level = risk.Level,

                explanation = risk.Explanation,

                alert = risk.Score >= 70,

                createdAt = now
            });
        })
        .RequireAuthorization("PamUser");

        // =========================================
        // 2. GET AUTHORIZED COMMAND HISTORY
        // =========================================

        app.MapGet("/api/commands", async (
            PamDbContext db,
            ClaimsPrincipal user) =>
        {
            int userId = int.Parse(
                user.FindFirstValue(
                    ClaimTypes.NameIdentifier
                )!
            );

            bool isAdmin =
                user.IsInRole("SuperAdmin");

            var query = db.Commands.AsNoTracking();

            // Developer can only view own commands
            if (!isAdmin)
            {
                query = query.Where(c =>
                    c.ActorId == userId
                );
            }

            var commands = await query
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .ToListAsync();

            return Results.Ok(commands);
        })
        .RequireAuthorization("PamUser");

        // =========================================
        // 3. GET COMMANDS FOR A SPECIFIC SESSION
        // =========================================

        app.MapGet(
            "/api/sessions/{id:int}/commands",
            async (
                int id,
                PamDbContext db,
                ClaimsPrincipal user) =>
        {
            int userId = int.Parse(
                user.FindFirstValue(
                    ClaimTypes.NameIdentifier
                )!
            );

            bool isAdmin =
                user.IsInRole("SuperAdmin");

            // Validate session ownership
            var session = await db.Sessions
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.Id == id &&
                    (isAdmin || s.UserId == userId)
                );

            if (session == null)
            {
                return Results.NotFound(new
                {
                    message = "Session not found."
                });
            }

            // Retrieve session command history
            var commands = await db.Commands
                .AsNoTracking()
                .Where(c => c.SessionId == id)
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .ToListAsync();

            return Results.Ok(commands);
        })
        .RequireAuthorization("PamUser");
    }
}