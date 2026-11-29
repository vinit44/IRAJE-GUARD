using IrajeGuard;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// =========================================
// 1. DATABASE CONFIGURATION
// =========================================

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

// =========================================
// 2. PASSWORD HASHING
// =========================================

builder.Services.AddScoped<
    IPasswordHasher<AdUser>,
    PasswordHasher<AdUser>
>();

// =========================================
// 3. COOKIE AUTHENTICATION
// =========================================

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

// =========================================
// 4. ROLE-BASED AUTHORIZATION
// =========================================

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
builder.Services.AddHostedService<SessionExpiryWorker>();
var app = builder.Build();

// =========================================
// 5. DATABASE INITIALIZATION
// =========================================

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

// =========================================
// 6. CSRF PROTECTION
// =========================================

app.Use(async (context, next) =>
{
    var method = context.Request.Method;

    bool changesData =
        HttpMethods.IsPost(method) ||
        HttpMethods.IsPut(method) ||
        HttpMethods.IsPatch(method) ||
        HttpMethods.IsDelete(method);

    if (context.Request.Path.StartsWithSegments("/api")
        && changesData
        && context.Request.Headers["X-PAM-Request"] != "1")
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

// =========================================
// 7. SECURITY MIDDLEWARE
// =========================================

app.UseAuthentication();

app.UseAuthorization();

// =========================================
// 8. HEALTH CHECK
// =========================================

app.MapGet("/", () => new
{
    project = "IrajeGuard PAM",
    status = "Backend running successfully",
    version = "1.0.0"
});

app.MapGet("/api/health", async (PamDbContext db) =>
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

// =========================================
// 9. LOGIN API
// =========================================

app.MapPost("/api/login", async (
    LoginRequest request,
    PamDbContext db,
    IPasswordHasher<AdUser> hasher,
    HttpContext context) =>
{
    if (string.IsNullOrWhiteSpace(request.Username)
        || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new
        {
            message = "Username and password are required."
        });
    }

    string username =
        request.Username.Trim().ToLowerInvariant();

    var user = await db.Users.FirstOrDefaultAsync(
        u => u.Username == username
    );

    if (user == null)
    {
        return Results.Unauthorized();
    }

    var result = hasher.VerifyHashedPassword(
        user,
        user.PasswordHash,
        request.Password
    );

    if (result == PasswordVerificationResult.Failed)
    {
        return Results.Unauthorized();
    }

    if (result ==
        PasswordVerificationResult.SuccessRehashNeeded)
    {
        user.PasswordHash = hasher.HashPassword(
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
        CookieAuthenticationDefaults.AuthenticationScheme
    );

    var principal = new ClaimsPrincipal(identity);

    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal,
        new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = false
        }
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

// =========================================
// 10. CURRENT USER API
// =========================================

app.MapGet("/api/me", (ClaimsPrincipal user) =>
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

// =========================================
// 11. SUPERADMIN PROTECTED API
// =========================================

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

// =========================================
// 12. LOGOUT API
// =========================================

app.MapPost("/api/logout", async (
    HttpContext context) =>
{
    await context.SignOutAsync(
        CookieAuthenticationDefaults.AuthenticationScheme
    );

    return Results.Ok(new
    {
        message = "Logout successful"
    });
})
.RequireAuthorization();
// Register privileged session APIs
app.MapSessionEndpoints();

app.MapCommandEndpoints();

app.Run();