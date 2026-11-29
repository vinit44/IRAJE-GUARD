using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IrajeGuard;

public static class SessionEndpoints
{
    // Allowed enterprise target servers
    private static readonly string[] AllowedTargets =
    {
        "prod-mysql-01",
        "fin-core-db",
        "ad-domain-01"
    };

    public static void MapSessionEndpoints(
        this WebApplication app)
    {
        // =====================================
        // 1. GET AVAILABLE TARGET SERVERS
        // =====================================

        app.MapGet("/api/targets", () =>
        {
            return Results.Ok(AllowedTargets);
        })
        .RequireAuthorization("PamUser");


        // =====================================
        // 2. START A PRIVILEGED SESSION
        // =====================================

        app.MapPost("/api/sessions", async (
            StartSessionRequest request,
            PamDbContext db,
            ClaimsPrincipal user) =>
        {
            if (string.IsNullOrWhiteSpace(request.Target)
                || !AllowedTargets.Contains(request.Target))
            {
                return Results.BadRequest(new
                {
                    message = "Invalid target server."
                });
            }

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

            int userId = int.Parse(
                user.FindFirstValue(
                    ClaimTypes.NameIdentifier
                )!
            );

            var now = DateTime.UtcNow;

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

            db.Sessions.Add(session);

            await db.SaveChangesAsync();

            return Results.Created(
                $"/api/sessions/{session.Id}",
                session
            );
        })
        .RequireAuthorization("PamUser");


        // =====================================
        // 3. GET PRIVILEGED SESSIONS
        // =====================================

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

            // Developers can only view their own sessions
            if (!isAdmin)
            {
                query = query.Where(
                    s => s.UserId == userId
                );
            }

            var now = DateTime.UtcNow;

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


        // =====================================
        // 4. GET SINGLE SESSION
        // =====================================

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

            if (session.Status == "Active"
                && session.ExpiresAt <= DateTime.UtcNow)
            {
                session.Status = "Expired";
            }

            return Results.Ok(session);
        })
        .RequireAuthorization("PamUser");


        // =====================================
        // 5. TERMINATE SESSION - SUPERADMIN ONLY
        // =====================================

        app.MapPost(
            "/api/sessions/{id:int}/terminate",
            async (int id, PamDbContext db) =>
        {
            var now = DateTime.UtcNow;

            // Atomically update only an active,
            // non-expired session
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
                bool exists = await db.Sessions
                    .AnyAsync(s => s.Id == id);

                if (!exists)
                {
                    return Results.NotFound(new
                    {
                        message = "Session not found."
                    });
                }

                return Results.Conflict(new
                {
                    message =
                        "Session is no longer active."
                });
            }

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