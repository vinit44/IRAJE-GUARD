using IrajeGuard;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// =============================================
// 1. DATABASE CONFIGURATION
// =============================================

var connectionString =
    builder.Configuration.GetConnectionString("Pam")
    ?? throw new InvalidOperationException(
        "MySQL connection string is missing."
    );

builder.Services.AddDbContext<PamDbContext>(options =>
{
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 0, 0))
    );
});

// =============================================
// 2. PASSWORD HASHING
// =============================================

builder.Services.AddScoped<
    IPasswordHasher<AdUser>,
    PasswordHasher<AdUser>
>();

// =============================================
// 3. COOKIE AUTHENTICATION
// =============================================

builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme
)
.AddCookie(options =>
{
    options.Cookie.Name = "pam_session";

    options.Cookie.HttpOnly = true;

    options.Cookie.SameSite = SameSiteMode.Strict;

    options.Cookie.Path = "/";

    options.Cookie.SecurePolicy =
        builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

    options.ExpireTimeSpan = TimeSpan.FromHours(1);

    options.SlidingExpiration = false;

    // Return 401 instead of redirecting to login
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode =
            StatusCodes.Status401Unauthorized;

        return Task.CompletedTask;
    };

    // Return 403 instead of redirecting
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode =
            StatusCodes.Status403Forbidden;

        return Task.CompletedTask;
    };
});

// =============================================
// 4. ROLE-BASED AUTHORIZATION
// =============================================

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdminOnly", policy =>
    {
        policy.RequireRole("SuperAdmin");
    });

    options.AddPolicy("PamUser", policy =>
    {
        policy.RequireRole(
            "Developer",
            "SuperAdmin"
        );
    });
});

// =============================================
// 5. SIGNALR AND BACKGROUND SERVICES
// =============================================

builder.Services.AddSignalR();

// Shared thread-safe audit queue
builder.Services.AddSingleton<AuditQueue>();

// Centralized SignalR notifications
builder.Services.AddSingleton<MonitoringEvents>();

// Background audit processing
builder.Services.AddHostedService<AuditWorker>();

// Automatic privileged session expiry
builder.Services.AddHostedService<SessionExpiryWorker>();

var app = builder.Build();

// =============================================
// 6. DATABASE INITIALIZATION
// =============================================

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<PamDbContext>();

    await db.Database.EnsureCreatedAsync();

    if (app.Environment.IsDevelopment())
    {
        await UserSeeder.SeedAsync(
            db,
            app.Configuration
        );
    }
}

// =============================================
// 7. CSRF PROTECTION
// =============================================

app.Use(async (context, next) =>
{
    var method = context.Request.Method;

    bool changesData =
        HttpMethods.IsPost(method) ||
        HttpMethods.IsPut(method) ||
        HttpMethods.IsPatch(method) ||
        HttpMethods.IsDelete(method);

    if (
        context.Request.Path.StartsWithSegments("/api")
        && changesData
        && context.Request.Headers["X-PAM-Request"] != "1"
    )
    {
        context.Response.StatusCode =
            StatusCodes.Status400BadRequest;

        await context.Response.WriteAsJsonAsync(new
        {
            message = "Required security header is missing."
        });

        return;
    }

    await next();
});

// =============================================
// 8. AUTHENTICATION AND AUTHORIZATION
// =============================================

app.UseAuthentication();

app.UseAuthorization();

// =============================================
// 9. DEFAULT API
// =============================================

app.MapGet("/", () => new
{
    project = "IrajeGuard PAM",

    status = "Backend running successfully",

    version = "1.0.0"
});

// =============================================
// 10. DATABASE HEALTH CHECK
// =============================================

app.MapGet("/api/health", async (
    PamDbContext db) =>
{
    bool connected =
        await db.Database.CanConnectAsync();

    return Results.Ok(new
    {
        project = "IrajeGuard PAM",

        database = connected
            ? "Connected"
            : "Disconnected"
    });
});

// =============================================
// 11. LOGIN API
// =============================================

app.MapPost("/api/login", async (
    LoginRequest request,
    PamDbContext db,
    IPasswordHasher<AdUser> hasher,
    HttpContext context,
    AuditQueue auditQueue) =>
{
    // Validate credentials
    if (string.IsNullOrWhiteSpace(request.Username)
        || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new
        {
            message =
                "Username and password are required."
        });
    }

    string username =
        request.Username.Trim().ToLowerInvariant();

    // Find user in MySQL
    var user = await db.Users.FirstOrDefaultAsync(
        u => u.Username == username
    );

    if (user == null)
    {
        return Results.Unauthorized();
    }

    // Verify password hash
    var result = hasher.VerifyHashedPassword(
        user,
        user.PasswordHash,
        request.Password
    );

    if (result == PasswordVerificationResult.Failed)
    {
        return Results.Unauthorized();
    }

    // Update outdated password hashes
    if (result ==
        PasswordVerificationResult.SuccessRehashNeeded)
    {
        user.PasswordHash = hasher.HashPassword(
            user,
            request.Password
        );

        await db.SaveChangesAsync();
    }

    // Generate authentication claims
    var claims = new List<Claim>
    {
        new Claim(
            ClaimTypes.NameIdentifier,
            user.Id.ToString()
        ),

        new Claim(
            ClaimTypes.Name,
            user.Username
        ),

        new Claim(
            ClaimTypes.Role,
            user.Role
        ),

        new Claim(
            "displayName",
            user.DisplayName
        ),

        new Claim(
            "dn",
            user.DistinguishedName
        )
    };

    var identity = new ClaimsIdentity(
        claims,
        CookieAuthenticationDefaults.AuthenticationScheme
    );

    var principal = new ClaimsPrincipal(identity);

    // Issue secure authentication cookie
    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal,
        new AuthenticationProperties
        {
            IsPersistent = false,

            AllowRefresh = false
        }
    );

    // Asynchronous audit event
    auditQueue.Enqueue(
        user.Id,
        "LOGIN_SUCCESS"
    );

    return Results.Ok(new
    {
        message = "Login successful",

        user = new
        {
            user.Id,
            user.Username,
            user.DisplayName,
            user.Role,
            user.DistinguishedName
        }
    });
});

// =============================================
// 12. CURRENT USER API
// =============================================

app.MapGet("/api/me", (
    ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        id = int.Parse(
            user.FindFirstValue(
                ClaimTypes.NameIdentifier
            )!
        ),

        username = user.Identity?.Name,

        displayName =
            user.FindFirstValue("displayName"),

        role =
            user.FindFirstValue(ClaimTypes.Role),

        distinguishedName =
            user.FindFirstValue("dn")
    });
})
.RequireAuthorization("PamUser");

// =============================================
// 13. SUPERADMIN VERIFICATION
// =============================================

app.MapGet("/api/admin/check", (
    ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        message = "SuperAdmin access granted",

        username = user.Identity?.Name,

        role = "SuperAdmin"
    });
})
.RequireAuthorization("SuperAdminOnly");

// =============================================
// 14. LOGOUT API
// =============================================

app.MapPost("/api/logout", async (
    HttpContext context,
    AuditQueue auditQueue) =>
{
    int userId = int.Parse(
        context.User.FindFirstValue(
            ClaimTypes.NameIdentifier
        )!
    );

    // Remove authentication cookie
    await context.SignOutAsync(
        CookieAuthenticationDefaults.AuthenticationScheme
    );

    // Record logout asynchronously
    auditQueue.Enqueue(
        userId,
        "LOGOUT"
    );

    return Results.Ok(new
    {
        message = "Logout successful"
    });
})
.RequireAuthorization("PamUser");

// =============================================
// 15. REGISTER ALL API ENDPOINTS
// =============================================

app.MapSessionEndpoints();

app.MapCommandEndpoints();

app.MapAuditEndpoints();

// =============================================
// 16. REGISTER SIGNALR HUB
// =============================================

app.MapHub<MonitoringHub>(
    "/hubs/monitor",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    }
);

// =============================================
// 17. START APPLICATION
// =============================================

app.Run();