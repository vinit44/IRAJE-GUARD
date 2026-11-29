using Microsoft.EntityFrameworkCore;

namespace IrajeGuard;

public static class AuditEndpoints
{
    public static void MapAuditEndpoints(
        this WebApplication app)
    {
        app.MapGet("/api/audit", async (
            PamDbContext db) =>
        {
            var audit = await db.Audit
                .AsNoTracking()
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .Take(200)
                .ToListAsync();

            return Results.Ok(audit);
        })
        .RequireAuthorization("SuperAdminOnly");
    }
}