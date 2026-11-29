using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IrajeGuard;

public static class CommandEndpoints
{
    public static void MapCommandEndpoints(
        this WebApplication app)
    {
        // =====================================
        // 1. SUBMIT AND ANALYZE COMMAND
        // =====================================

        app.MapPost(
            "/api/sessions/{id:int}/commands",
            async (
                int id,
                CommandRequest request,
                PamDbContext db,
                ClaimsPrincipal user) =>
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

            // Find the privileged session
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

            // Validate session status
            if (session.Status != "Active"
                || session.ExpiresAt <= now)
            {
                return Results.Conflict(new
                {
                    message =
                        "Session is expired or terminated."
                });
            }

            // Analyze command using risk engine
            var risk = RiskEngine.Analyze(
                request.Command,
                now
            );

            // Begin database transaction
            await using var transaction =
                await db.Database.BeginTransactionAsync();

            // Atomically validate and update session risk
            int updated = await db.Sessions
                .Where(s =>
                    s.Id == id &&
                    s.UserId == userId &&
                    s.Status == "Active" &&
                    s.ExpiresAt > now
                )
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        s => s.Risk,
                        s => s.Risk > risk.Score
                            ? s.Risk
                            : risk.Score
                    )
                );

            if (updated == 0)
            {
                await transaction.RollbackAsync();

                return Results.Conflict(new
                {
                    message =
                        "Session is no longer active."
                });
            }

            // Create command log
            var commandLog = new CommandLog
            {
                SessionId = id,

                ActorId = userId,

                Command = request.Command.Trim(),

                Risk = risk.Score,

                Explanation = risk.Explanation,

                CreatedAt = now
            };

            // Persist command history
            db.Commands.Add(commandLog);

            await db.SaveChangesAsync();

            await transaction.CommitAsync();

            // Return risk analysis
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


        // =====================================
        // 2. GET ALL AUTHORIZED COMMAND LOGS
        // =====================================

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

            var query = db.Commands
                .AsNoTracking();

            // Developer sees only own command history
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


        // =====================================
        // 3. GET COMMANDS FOR A SPECIFIC SESSION
        // =====================================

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