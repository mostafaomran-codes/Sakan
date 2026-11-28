using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sakan.DAL.Constants;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ApplicationUser;

namespace Sakan.DAL
{
    public static class DatabaseInitializer
    {
        public static void InitializeDatabase(this IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;

            // 1) Apply migrations. If EF says "pending model changes", someone changed an entity without a migration.
            sp.GetRequiredService<ApplicationDbContext>().Database.Migrate();

            // 2) Roles
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in new[] { Roles.Admin, Roles.Host, Roles.Guest })
            {
                if (!roleManager.RoleExistsAsync(role).GetAwaiter().GetResult())
                    roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
            }

            // 3) First admin (from appsettings: Seed:AdminEmail / Seed:AdminPassword)
            var config = sp.GetRequiredService<IConfiguration>();
            var email = config["Seed:AdminEmail"];
            var password = config["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return;

            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            if (userManager.FindByEmailAsync(email).GetAwaiter().GetResult() != null)
                return;

            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "System Admin",
                DisplayName = "Admin",
                Gender = Gender.Male,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = userManager.CreateAsync(admin, password).GetAwaiter().GetResult();
            if (result.Succeeded)
                userManager.AddToRoleAsync(admin, Roles.Admin).GetAwaiter().GetResult();
        }
    }
}