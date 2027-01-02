using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Infrastructure.Identity;
using OnlineExamer.Infrastructure.Persistence;

namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>Brings the database up to date at startup and fills a new one.</summary>
public sealed class DatabaseInitializer(
    ExamerDbContext context,
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    ExamFileLoader examFiles)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await context.Database.MigrateAsync(cancellationToken);
        await SeedRolesAndAdminAsync();
        await examFiles.LoadChangedAsync(cancellationToken);
    }

    private async Task SeedRolesAndAdminAsync()
    {
        foreach (var role in new[] { Roles.Admin, Roles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                ThrowIfFailed(await roleManager.CreateAsync(new IdentityRole(role)));
            }
        }

        if (!await userManager.Users.AnyAsync())
        {
            var admin = new ApplicationUser { UserName = "admin", Email = "nickolaynanov17@gmail.com", EmailConfirmed = true };
            ThrowIfFailed(await userManager.CreateAsync(admin, "fr3s7ed23"));
            ThrowIfFailed(await userManager.AddToRoleAsync(admin, Roles.Admin));
        }
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
