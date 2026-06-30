using Users.API.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace Users.API.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        try
        {
            var context     = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole<int>>>();
            var logger      = services.GetRequiredService<ILogger<Program>>();


            // Seed Identity Roles 
            string[] identityRoles = ["Admin", "Manager", "User"];
            foreach (var roleName in identityRoles)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole<int>(roleName));
                    logger.LogInformation("Identity role '{Role}' seeded", roleName);
                }
            }

            // Seed custom application Roles table
            string[][] customRoles =
            [
                ["Admin",   "Full system access"],
                ["Manager", "Manage users and content"],
                ["User",    "Standard user access"]
            ];

            foreach (var roleData in customRoles)
            {
                var exists = context.Roles.Any(r => r.RoleName == roleData[0]);
                if (!exists)
                {
                    context.Roles.Add(new Role
                    {
                        RoleName    = roleData[0],
                        Description = roleData[1],
                        IsActive    = true,
                        CreatedAt   = DateTime.UtcNow
                    });
                }
            }
            await context.SaveChangesAsync();

            // Seed Admin User
            const string adminEmail = "admin@hazelsoft.com";
            if (await userManager.FindByEmailAsync(adminEmail) is null)
            {
                var admin = new ApplicationUser
                {
                    FirstName      = "System",
                    LastName       = "Admin",
                    UserName       = adminEmail,
                    Email          = adminEmail,
                    EmailConfirmed = true, // pre confirmed seed user
                    IsActive       = true,
                    CreatedAt      = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(admin, "Admin@123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, "Admin");
                    logger.LogInformation("Admin user seeded: {Email} (Id: {UserId})", adminEmail, admin.Id);
                }
                else
                {
                    logger.LogError("Failed to seed admin: {Errors}",
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
        catch (Exception ex)
        {
            var logger = serviceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "An error occurred during database seeding");
            throw;
        }
    }
}
