using Microsoft.AspNetCore.Identity;
using Order_Management_System.Entity;

namespace Order_Management_System.Security
{
    /// <summary>Creates the Admin/Customer roles and (optionally) the first admin account.</summary>
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<Application_user>>();
            var configuration = services.GetRequiredService<IConfiguration>();

            foreach (var role in new[] { RoleNames.Admin, RoleNames.Customer })
            {
                if (await roleManager.RoleExistsAsync(role))
                    continue;

                var created = await roleManager.CreateAsync(new IdentityRole(role));
                if (!created.Succeeded)
                    throw new InvalidOperationException(
                        "Could not create role " + role + ": " + string.Join(" | ", created.Errors.Select(e => e.Description)));
            }

            // The admin account comes from configuration (user-secrets / environment). Nothing is hard-coded.
            var email = configuration["Admin:Email"];
            var password = configuration["Admin:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Admin:Email / Admin:Password are not configured; no admin account was created.");
                return;
            }

            var existing = await userManager.FindByEmailAsync(email);
            if (existing != null)
            {
                if (!await userManager.IsInRoleAsync(existing, RoleNames.Admin))
                    logger.LogWarning("A user with the configured admin email exists but is not an Admin; it was left unchanged.");
                return;
            }

            var admin = new Application_user { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    "Could not create the admin user: " + string.Join(" | ", result.Errors.Select(e => e.Description)));

            var roleResult = await userManager.AddToRoleAsync(admin, RoleNames.Admin);
            if (!roleResult.Succeeded)
                throw new InvalidOperationException(
                    "Could not assign the Admin role: " + string.Join(" | ", roleResult.Errors.Select(e => e.Description)));
        }
    }
}
