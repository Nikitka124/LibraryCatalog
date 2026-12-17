using Microsoft.AspNetCore.Identity;

namespace LibraryCatalog.Data;

// Створення ролей Admin і User та облікових записів з конфігурації (день 10).
// Паролі не зберігаються в коді: секція "SeedAccounts" задається в User Secrets
// (dotnet user-secrets) або змінними середовища SeedAccounts__AdminPassword тощо.
public static class IdentitySeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        foreach (var role in new[] { AdminRole, UserRole })
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        await EnsureUserAsync(userManager, config["SeedAccounts:AdminEmail"],
            config["SeedAccounts:AdminPassword"], AdminRole, logger);
        await EnsureUserAsync(userManager, config["SeedAccounts:UserEmail"],
            config["SeedAccounts:UserPassword"], UserRole, logger);
    }

    private static async Task EnsureUserAsync(UserManager<IdentityUser> userManager,
        string? email, string? password, string role, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Обліковий запис для ролі {Role} не створено: не задано email або пароль.", role);
            return;
        }
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogError("Не вдалося створити {Email}: {Errors}", email,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }
            logger.LogInformation("Створено обліковий запис {Email} з роллю {Role}", email, role);
        }
        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
    }
}
