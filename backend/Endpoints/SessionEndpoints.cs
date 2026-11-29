using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IrajeGuard;

public static class SessionEndpoints
{
    // Allowed simulated target servers
    private static readonly string[] AllowedTargets =
    {
        "prod-mysql-01",
        "fin-core-db",
        "ad-domain-01"
    };

    public static void MapSessionEndpoints(
        this WebApplication app)
    {
        // =========================================
        // 1. GET AVAILABLE TARGET SERVERS
        // =========================================

        app.MapGet("/api/targets", () =>
        {
            return Results.Ok(AllowedTargets);
        })
        .RequireAuthorization("PamUser");

        // =========================================
        // 2. START PRIVILEGED SESSION
        // =========================================

        app.MapPost("/api/sessions", async (
            StartSessionRequest request,
            PamDbContext db,
            ClaimsPrincipal user,
            AuditQueue auditQueue,
            MonitoringEvents monitor) =>
        {
            // Validate target server
            if (string.IsNullOrWhiteSpace(request.Target)
                || !AllowedTargets.Contains(request.Target))
            {
                return Results.BadRequest(new
                {
                    message = "Invalid target server."
                });
            }

            // Validate justification
            if (string.IsNullOrWhiteSpace(request.Reason)
                || request.Reason.Trim().Length < 5
                || request.Reason.Length > 500)
            {
                return Results.BadRequest(new
                {
                    message =
                        "Justification must contain 5 to 500 characters."
                });
            }

            // Get authenticated user ID
            int userId = int.Parse(
                user.FindFirstValue(
                    ClaimTypes.NameIdentifier
                )!
            );

            var now = DateTime.UtcNow;

            // Create temporary JIT session
            var session = new PrivilegedSession
            {
                UserId = userId,

                Target = request.Target,

                Reason = request.Reason.Trim(),

                StartedAt = now,

                ExpiresAt = now.AddMinutes(15),

                Status = "Active",

                Risk = 0
            };

            // Save session to MySQL
            db.Sessions.Add(session);

            await db.SaveChangesAsync();

            // Add asynchronous audit event
            auditQueue.Enqueue(
                userId,
                "SESSION_STARTED",
                session.Id
            );

            // Send real-time SignalR update
            await monitor.SessionChanged(
                userId,
                session.Id,
                session.Status
            );

            return Results.Created(
                $"/api/sessions/{session.Id}",
                session
            );
        })
        .RequireAuthorization("PamUser");

        // =========================================
        // 3. GET AUTHORIZED SESSIONS
        // =========================================

        app.MapGet("/api/sessions", async (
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

            var query = db.Sessions.AsNoTracking();

            // Developer can only view own sessions
            if (!isAdmin)
            {
                query = query.Where(
                    s => s.UserId == userId
                );
            }

            var now = DateTime.UtcNow;

            // Join sessions with user details
            var sessions = await (
                from session in query

                join account in db.Users
                on session.UserId equals account.Id

                orderby session.StartedAt descending

                select new
                {
                    session.Id,

                    session.UserId,

                    username = account.Username,

                    displayName = account.DisplayName,

                    session.Target,

                    session.Reason,

                    session.StartedAt,

                    session.ExpiresAt,

                    Status =
                        session.Status == "Active"
                        && session.ExpiresAt <= now
                        ? "Expired"
                        : session.Status,

                    session.Risk
                }
            ).ToListAsync();

            return Results.Ok(sessions);
        })
        .RequireAuthorization("PamUser");

        // =========================================
        // 4. GET SINGLE SESSION
        // =========================================

        app.MapGet("/api/sessions/{id:int}", async (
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

            // Return effective expiry status
            if (session.Status == "Active"
                && session.ExpiresAt <= DateTime.UtcNow)
            {
                session.Status = "Expired";
            }

            return Results.Ok(session);
        })
        .RequireAuthorization("PamUser");

        // =========================================
        // 5. TERMINATE SESSION - SUPERADMIN ONLY
        // =========================================

        app.MapPost(
            "/api/sessions/{id:int}/terminate",
            async (
                int id,
                PamDbContext db,
                ClaimsPrincipal user,
                AuditQueue auditQueue,
                MonitoringEvents monitor) =>
        {
            // Find session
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

            var now = DateTime.UtcNow;

            // Atomically terminate an active session
            int updated = await db.Sessions
                .Where(s =>
                    s.Id == id &&
                    s.Status == "Active" &&
                    s.ExpiresAt > now
                )
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        s => s.Status,
                        "Terminated"
                    )
                );

            if (updated == 0)
            {
                return Results.Conflict(new
                {
                    message =
                        "Session is no longer active."
                });
            }

            // Get administrator ID
            int adminId = int.Parse(
                user.FindFirstValue(
                    ClaimTypes.NameIdentifier
                )!
            );

            // Record administrator action
            auditQueue.Enqueue(
                adminId,
                "SESSION_TERMINATED",
                id
            );

            // Notify administrator and session owner
            await monitor.SessionChanged(
                session.UserId,
                id,
                "Terminated"
            );

            return Results.Ok(new
            {
                message =
                    "Privileged session terminated successfully.",

                sessionId = id,

                status = "Terminated"
            });
        })
        .RequireAuthorization("SuperAdminOnly");
    }
}