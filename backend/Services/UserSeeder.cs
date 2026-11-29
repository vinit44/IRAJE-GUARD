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

        bool resetPasswords =
            config.GetValue<bool>("Demo:ResetPasswords");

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
            var user = await db.Users
                .FirstOrDefaultAsync(
                    u => u.Username == account.Username
                );

            if (user != null && !resetPasswords)
            {
                Console.WriteLine(
                    $"Existing account retained: {account.Username}"
                );

                continue;
            }

            if (string.IsNullOrWhiteSpace(account.Password)
                || account.Password.Length < 12)
            {
                throw new InvalidOperationException(
                    $"Configure a password of at least 12 characters for {account.Username}"
                );
            }

            if (user == null)
            {
                user = new AdUser
                {
                    Username = account.Username,
                    DisplayName = account.DisplayName,
                    Role = account.Role,
                    DistinguishedName = account.DN
                };

                user.PasswordHash =
                    hasher.HashPassword(
                        user,
                        account.Password
                    );

                db.Users.Add(user);

                Console.WriteLine(
                    $"Account created: {account.Username}"
                );
            }
            else
            {
                user.PasswordHash =
                    hasher.HashPassword(
                        user,
                        account.Password
                    );

                Console.WriteLine(
                    $"Password reset successful: {account.Username}"
                );
            }
        }

        await db.SaveChangesAsync();

        Console.WriteLine(
            "User seeding completed successfully."
        );
    }
}