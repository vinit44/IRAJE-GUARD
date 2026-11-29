using IrajeGuard;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using MySqlConnector;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. LOCAL OR CLOUD DATABASE CONFIGURATION
// ==========================================

string? connectionString =
    builder.Configuration.GetConnectionString("Pam");

if (string.IsNullOrWhiteSpace(connectionString))
{
    var mysqlHost = builder.Configuration["MYSQLHOST"];

    if (string.IsNullOrWhiteSpace(mysqlHost))
    {
        throw new InvalidOperationException(
            "MySQL connection configuration is missing."
        );
    }

    var mysql = new MySqlConnectionStringBuilder
    {
        Server = mysqlHost,

        Port = uint.Parse(
            builder.Configuration["MYSQLPORT"] ?? "3306"
        ),

        Database =
            builder.Configuration["MYSQLDATABASE"]
            ?? "railway",

        UserID =
            builder.Configuration["MYSQLUSER"]
            ?? throw new InvalidOperationException(
                "MYSQLUSER missing."
            ),

        Password =
            builder.Configuration["MYSQLPASSWORD"]
            ?? throw new InvalidOperationException(
                "MYSQLPASSWORD missing."
            ),

        // Return matched rows for conditional updates
        UseAffectedRows = false
    };

    connectionString = mysql.ConnectionString;
}

builder.Services.AddDbContext<PamDbContext>(options =>
{
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(
            new Version(8, 0, 0)
        )
    );
});

// ==========================================
// 2. PASSWORD HASHING
// ==========================================

builder.Services.AddScoped<
    IPasswordHasher<AdUser>,
    PasswordHasher<AdUser>
>();

// ==========================================
// 3. COOKIE AUTHENTICATION
// ==========================================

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

    options.ExpireTimeSpan =
        TimeSpan.FromHours(1);

    options.SlidingExpiration = false;

    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = 401;

        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied =
        context =>
    {
        context.Response.StatusCode = 403;

        return Task.CompletedTask;
    };
});

// ==========================================
// 4. ROLE-BASED AUTHORIZATION
// ==========================================

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        "SuperAdminOnly",
        policy =>
        {
            policy.RequireRole("SuperAdmin");
        }
    );

    options.AddPolicy(
        "PamUser",
        policy =>
        {
            policy.RequireRole(
                "Developer",
                "SuperAdmin"
            );
        }
    );
});

// ==========================================
// 5. LOGIN RATE LIMITING
// ==========================================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;

    options.AddFixedWindowLimiter(
        "login",
        limiter =>
        {
            limiter.PermitLimit = 10;

            limiter.Window =
                TimeSpan.FromMinutes(1);

            limiter.QueueLimit = 0;
        }
    );
});

// ==========================================
// 6. SIGNALR AND BACKGROUND SERVICES
// ==========================================

builder.Services.AddSignalR();

builder.Services.AddSingleton<AuditQueue>();

builder.Services.AddSingleton<MonitoringEvents>();

builder.Services.AddHostedService<AuditWorker>();

builder.Services
    .AddHostedService<SessionExpiryWorker>();

var app = builder.Build();

// ==========================================
// 7. DATABASE INITIALIZATION
// ==========================================

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<PamDbContext>();

    await db.Database.EnsureCreatedAsync();

    bool seedEnabled =
        app.Environment.IsDevelopment()
        || app.Configuration.GetValue<bool>(
            "Demo:SeedEnabled"
        );

    if (seedEnabled)
    {
        await UserSeeder.SeedAsync(
            db,
            app.Configuration
        );
    }
}

// ==========================================
// 8. SERVE REACT FRONTEND
// ==========================================

if (Directory.Exists(
    Path.Combine(
        app.Environment.ContentRootPath,
        "wwwroot"
    )))
{
    app.UseDefaultFiles();

    app.UseStaticFiles();
}

app.UseRouting();

// ==========================================
// 9. CSRF AND ORIGIN VALIDATION
// ==========================================

app.Use(async (context, next) =>
{
    var method = context.Request.Method;

    bool changesData =
        HttpMethods.IsPost(method) ||
        HttpMethods.IsPut(method) ||
        HttpMethods.IsPatch(method) ||
        HttpMethods.IsDelete(method);

    bool apiRequest =
        context.Request.Path.StartsWithSegments(
            "/api"
        );

    bool hubRequest =
        context.Request.Path.StartsWithSegments(
            "/hubs"
        );

    if (apiRequest &&
        changesData &&
        context.Request.Headers["X-PAM-Request"] != "1")
    {
        context.Response.StatusCode = 400;

        await context.Response.WriteAsJsonAsync(new
        {
            message =
                "Required security header is missing."
        });

        return;
    }

    // Validate browser origins in cloud deployment
    if (!app.Environment.IsDevelopment() &&
        ((apiRequest && changesData) || hubRequest))
    {
        string origin =
            context.Request.Headers["Origin"]
                .ToString();

        string? allowedOrigin =
            app.Configuration["PublicOrigin"];

        if (!string.IsNullOrEmpty(origin) &&
            !string.Equals(
                origin.TrimEnd('/'),
                allowedOrigin?.TrimEnd('/'),
                StringComparison.OrdinalIgnoreCase
            ))
        {
            context.Response.StatusCode = 403;

            return;
        }
    }

    await next();
});

// ==========================================
// 10. SECURITY MIDDLEWARE
// ==========================================

app.UseAuthentication();

app.UseAuthorization();

app.UseRateLimiter();

// ==========================================
// 11. DEFAULT ENDPOINT
// ==========================================

app.MapGet("/", () => new
{
    project = "IrajeGuard PAM",

    status = "Backend running successfully",

    version = "1.0.0"
});

// ==========================================
// 12. DATABASE HEALTH CHECK
// ==========================================

app.MapGet("/api/health", async (
    PamDbContext db) =>
{
    bool connected =
        await db.Database.CanConnectAsync();

    return Results.Json(
        new
        {
            project = "IrajeGuard PAM",

            database = connected
                ? "Connected"
                : "Disconnected"
        },

        statusCode: connected ? 200 : 503
    );
});

// ==========================================
// 13. LOGIN API
// ==========================================

app.MapPost("/api/login", async (
    LoginRequest request,
    PamDbContext db,
    IPasswordHasher<AdUser> hasher,
    HttpContext context,
    AuditQueue auditQueue) =>
{
    if (string.IsNullOrWhiteSpace(request.Username)
        || string.IsNullOrWhiteSpace(request.Password)
        || request.Username.Length > 100
        || request.Password.Length > 256)
    {
        return Results.BadRequest(new
        {
            message =
                "Invalid username or password format."
        });
    }

    string username =
        request.Username.Trim()
            .ToLowerInvariant();

    var user = await db.Users
        .FirstOrDefaultAsync(
            u => u.Username == username
        );

    if (user == null)
    {
        return Results.Unauthorized();
    }

    var result =
        hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password
        );

    if (result ==
        PasswordVerificationResult.Failed)
    {
        return Results.Unauthorized();
    }

    if (result ==
        PasswordVerificationResult.SuccessRehashNeeded)
    {
        user.PasswordHash =
            hasher.HashPassword(
                user,
                request.Password
            );

        await db.SaveChangesAsync();
    }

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
        CookieAuthenticationDefaults
            .AuthenticationScheme
    );

    var principal =
        new ClaimsPrincipal(identity);

    await context.SignInAsync(
        CookieAuthenticationDefaults
            .AuthenticationScheme,

        principal,

        new AuthenticationProperties
        {
            IsPersistent = false,

            AllowRefresh = false
        }
    );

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
})
.RequireRateLimiting("login");

// ==========================================
// 14. CURRENT USER API
// ==========================================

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
            user.FindFirstValue(
                ClaimTypes.Role
            ),

        distinguishedName =
            user.FindFirstValue("dn")
    });
})
.RequireAuthorization("PamUser");

// ==========================================
// 15. SUPERADMIN VERIFICATION
// ==========================================

app.MapGet("/api/admin/check", (
    ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        message =
            "SuperAdmin access granted",

        username = user.Identity?.Name,

        role = "SuperAdmin"
    });
})
.RequireAuthorization("SuperAdminOnly");

// ==========================================
// 16. LOGOUT API
// ==========================================

app.MapPost("/api/logout", async (
    HttpContext context,
    AuditQueue auditQueue) =>
{
    int userId = int.Parse(
        context.User.FindFirstValue(
            ClaimTypes.NameIdentifier
        )!
    );

    await context.SignOutAsync(
        CookieAuthenticationDefaults
            .AuthenticationScheme
    );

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

// ==========================================
// 17. REGISTER APPLICATION ENDPOINTS
// ==========================================

app.MapSessionEndpoints();

app.MapCommandEndpoints();

app.MapAuditEndpoints();

// ==========================================
// 18. REGISTER SIGNALR HUB
// ==========================================

app.MapHub<MonitoringHub>(
    "/hubs/monitor",
    options =>
    {
        options.CloseOnAuthenticationExpiration =
            true;
    }
);

// ==========================================
// 19. START APPLICATION
// ==========================================

app.Run();