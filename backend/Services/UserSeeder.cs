using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IrajeGuard;

public static class UserSeeder
{
    public static async Task SeedAsync(
        PamDbContext db,
        IConfiguration config)
    {
        var hasher = new PasswordHasher<AdUser>();

        var accounts = new[]
        {
            (
                Username: "vinit",
                DisplayName: "Vinit Dabholkar",
                Role: "Developer",
                DN: "CN=Vinit Dabholkar,OU=Developers,DC=iraje,DC=local",
                Password: config["Demo:DeveloperPassword"]
            ),
            (
                Username: "admin",
                DisplayName: "PAM Administrator",
                Role: "SuperAdmin",
                DN: "CN=PAM Administrator,OU=Admins,DC=iraje,DC=local",
                Password: config["Demo:AdminPassword"]
            )
        };

        foreach (var account in accounts)
        {
            bool exists = await db.Users.AnyAsync(
                u => u.Username == account.Username
            );

            if (exists)
                continue;

            if (string.IsNullOrWhiteSpace(account.Password)
                || account.Password.Length < 12)
            {
                throw new InvalidOperationException(
                    $"Set a demo password of at least 12 characters for {account.Username}"
                );
            }

            var user = new AdUser
            {
                Username = account.Username,
                DisplayName = account.DisplayName,
                Role = account.Role,
                DistinguishedName = account.DN
            };

            user.PasswordHash = hasher.HashPassword(
                user,
                account.Password
            );

            db.Users.Add(user);
        }

        await db.SaveChangesAsync();
    }
}