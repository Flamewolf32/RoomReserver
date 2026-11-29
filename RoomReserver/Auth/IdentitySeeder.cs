using Microsoft.AspNetCore.Identity;

namespace RoomReserver.Auth;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        foreach (var role in new[] { Roles.Staff, Roles.Student })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        await EnsureUserAsync(userManager, config["SeedAdmin:Email"], config["SeedAdmin:Password"], Roles.Staff);
        await EnsureUserAsync(userManager, config["SeedStudent:Email"], config["SeedStudent:Password"], Roles.Student);
    }

    private static async Task EnsureUserAsync(UserManager<IdentityUser> users, string? email, string? password, string role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };

            var created = await users.CreateAsync(user);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException($"Could not create {email}: " +
                    string.Join("; ", created.Errors.Select(e => e.Description)));
            }

            await users.AddPasswordAsync(user, password);
        }

        if (!await users.IsInRoleAsync(user, role))
        {
            await users.AddToRoleAsync(user, role);
        }
    }
}
