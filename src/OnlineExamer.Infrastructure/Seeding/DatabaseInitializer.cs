using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineExamer.Application.Common;
using OnlineExamer.Infrastructure.Identity;
using OnlineExamer.Infrastructure.Persistence;

namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>Brings the database up to date at startup and fills a new one.</summary>
public sealed class DatabaseInitializer(
    ExamerDbContext context,
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<FirstAdminOptions> firstAdmin,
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
            await CreateFirstAdminAsync(firstAdmin.Value);
        }
    }

    private async Task CreateFirstAdminAsync(FirstAdminOptions account)
    {
        if (account.Email.Length == 0 || account.Password.Length == 0)
        {
            throw new InvalidOperationException("The site has no accounts yet. Set Admin:Email and Admin:Password to create the first admin.");
        }

        var admin = new ApplicationUser { UserName = account.UserName, Email = account.Email, EmailConfirmed = true };
        ThrowIfFailed(await userManager.CreateAsync(admin, account.Password));
        ThrowIfFailed(await userManager.AddToRoleAsync(admin, Roles.Admin));
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
